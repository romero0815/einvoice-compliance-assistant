using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace EInvoice.Validation;

public enum DocumentKind
{
    Invoice,
    CreditNote
}

/// <summary>The subset of a UBL 2.1 document that the validation rules need.</summary>
public sealed record ElectronicDocument
{
    public required DocumentKind Kind { get; init; }
    public required string Number { get; init; }
    public string? Uuid { get; init; }
    public string? IssueDate { get; init; }
    public string? IssueTime { get; init; }
    public string? Environment { get; init; }
    public string? SupplierId { get; init; }
    public string? CustomerId { get; init; }
    public decimal? LineExtensionAmount { get; init; }
    public decimal? PayableAmount { get; init; }
    public string? AuthorizationNumber { get; init; }
    public string? AuthorizedPrefix { get; init; }
    public long? AuthorizedFrom { get; init; }

    /// <summary>Header-level tax totals, keyed by DIAN tax code (01 IVA, 03 ICA, 04 INC).</summary>
    public IReadOnlyDictionary<string, decimal> Taxes { get; init; } = new Dictionary<string, decimal>();

    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Sts = "dian:gov:co:facturaelectronica:Structures-2-1";

    /// <exception cref="InvalidDocumentException">The XML is malformed or is not a supported document.</exception>
    public static ElectronicDocument Parse(Stream xml)
    {
        // Uploaded XML is untrusted: no DTDs and no external entities (XXE).
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

        XElement root;
        try
        {
            using var reader = XmlReader.Create(xml, settings);
            root = XDocument.Load(reader).Root!;
        }
        catch (XmlException ex)
        {
            throw new InvalidDocumentException($"The XML is not well formed (line {ex.LineNumber}).", ex);
        }

        var kind = (root.Name.NamespaceName, root.Name.LocalName) switch
        {
            ("urn:oasis:names:specification:ubl:schema:xsd:Invoice-2", "Invoice") => DocumentKind.Invoice,
            ("urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2", "CreditNote") => DocumentKind.CreditNote,
            _ => throw new InvalidDocumentException($"Unsupported root element '{root.Name.LocalName}'.")
        };

        var control = root.Descendants(Sts + "InvoiceControl").FirstOrDefault();
        var range = control?.Element(Sts + "AuthorizedInvoices");
        var totals = root.Element(Cac + "LegalMonetaryTotal");

        return new ElectronicDocument
        {
            Kind = kind,
            Number = Text(root.Element(Cbc + "ID")) ?? throw new InvalidDocumentException("cbc:ID is missing."),
            Uuid = Text(root.Element(Cbc + "UUID")),
            IssueDate = Text(root.Element(Cbc + "IssueDate")),
            IssueTime = Text(root.Element(Cbc + "IssueTime")),
            Environment = Text(root.Element(Cbc + "ProfileExecutionID")),
            SupplierId = PartyId(root, "AccountingSupplierParty"),
            CustomerId = PartyId(root, "AccountingCustomerParty"),
            LineExtensionAmount = Amount(totals?.Element(Cbc + "LineExtensionAmount")),
            PayableAmount = Amount(totals?.Element(Cbc + "PayableAmount")),
            AuthorizationNumber = Text(control?.Element(Sts + "InvoiceAuthorization")),
            AuthorizedPrefix = Text(range?.Element(Sts + "Prefix")),
            AuthorizedFrom = Integer(range?.Element(Sts + "From")),
            Taxes = ReadTaxes(root)
        };
    }

    private static Dictionary<string, decimal> ReadTaxes(XElement root)
    {
        var taxes = new Dictionary<string, decimal>();
        foreach (var total in root.Elements(Cac + "TaxTotal"))
        {
            var code = Text(total.Descendants(Cac + "TaxScheme").FirstOrDefault()?.Element(Cbc + "ID"));
            if (code is not null)
            {
                taxes[code] = taxes.GetValueOrDefault(code) + (Amount(total.Element(Cbc + "TaxAmount")) ?? 0m);
            }
        }

        return taxes;
    }

    private static string? PartyId(XElement root, string party) =>
        Text(root.Element(Cac + party)?.Element(Cac + "Party")?.Element(Cac + "PartyTaxScheme")?.Element(Cbc + "CompanyID"));

    private static string? Text(XElement? element) =>
        string.IsNullOrWhiteSpace(element?.Value) ? null : element.Value.Trim();

    private static decimal? Amount(XElement? element)
    {
        if (Text(element) is not { } text)
        {
            return null;
        }

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDocumentException($"'{element!.Name.LocalName}' is not a valid amount.");
    }

    private static long? Integer(XElement? element)
    {
        if (Text(element) is not { } text)
        {
            return null;
        }

        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDocumentException($"'{element!.Name.LocalName}' is not a valid number.");
    }
}

public sealed class InvalidDocumentException(string message, Exception? inner = null) : Exception(message, inner);
