"""Generates the synthetic sample documents. Every value is invented.

The hashes are calculated here independently of the .NET code, so the tests
compare two implementations instead of one with itself.
"""
import hashlib
from pathlib import Path

KEY = "synthetic-technical-key-for-samples-only"
PIN = "00000"
SUPPLIER, CUSTOMER = "999999991", "999999992"
DATE, TIME = "2027-01-15", "10:30:00-05:00"
NET, IVA, TOTAL = "100000.00", "19000.00", "119000.00"
OUT = Path(__file__).parent


def code(number: str, secret: str) -> str:
    text = f"{number}{DATE}{TIME}{NET}01{IVA}040.00030.00{TOTAL}{SUPPLIER}{CUSTOMER}{secret}2"
    return hashlib.sha384(text.encode()).hexdigest()


def party(tag: str, nit: str, name: str) -> str:
    return f"""  <cac:{tag}>
    <cac:Party>
      <cac:PartyTaxScheme>
        <cbc:RegistrationName>{name}</cbc:RegistrationName>
        <cbc:CompanyID schemeAgencyID="195" schemeName="31">{nit}</cbc:CompanyID>
      </cac:PartyTaxScheme>
    </cac:Party>
  </cac:{tag}>"""


def document(root: str, number: str, prefix: str, uuid: str, scheme: str) -> str:
    return f"""<?xml version="1.0" encoding="UTF-8"?>
<!-- Synthetic and incomplete on purpose: not a valid DIAN submission. -->
<{root} xmlns="urn:oasis:names:specification:ubl:schema:xsd:{root}-2"
  xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
  xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
  xmlns:ext="urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2"
  xmlns:sts="dian:gov:co:facturaelectronica:Structures-2-1">
  <ext:UBLExtensions>
    <ext:UBLExtension>
      <ext:ExtensionContent>
        <sts:DianExtensions>
          <sts:InvoiceControl>
            <sts:InvoiceAuthorization>00000000000001</sts:InvoiceAuthorization>
            <sts:AuthorizedInvoices>
              <sts:Prefix>{prefix}</sts:Prefix>
              <sts:From>1000</sts:From>
              <sts:To>2000</sts:To>
            </sts:AuthorizedInvoices>
          </sts:InvoiceControl>
        </sts:DianExtensions>
      </ext:ExtensionContent>
    </ext:UBLExtension>
  </ext:UBLExtensions>
  <cbc:ProfileExecutionID>2</cbc:ProfileExecutionID>
  <cbc:ID>{number}</cbc:ID>
  <cbc:UUID schemeID="2" schemeName="{scheme}">{uuid}</cbc:UUID>
  <cbc:IssueDate>{DATE}</cbc:IssueDate>
  <cbc:IssueTime>{TIME}</cbc:IssueTime>
{party("AccountingSupplierParty", SUPPLIER, "Synthetic Supplier")}
{party("AccountingCustomerParty", CUSTOMER, "Synthetic Customer")}
  <cac:TaxTotal>
    <cbc:TaxAmount currencyID="COP">{IVA}</cbc:TaxAmount>
    <cac:TaxSubtotal>
      <cbc:TaxableAmount currencyID="COP">{NET}</cbc:TaxableAmount>
      <cbc:TaxAmount currencyID="COP">{IVA}</cbc:TaxAmount>
      <cac:TaxCategory>
        <cbc:Percent>19.00</cbc:Percent>
        <cac:TaxScheme>
          <cbc:ID>01</cbc:ID>
          <cbc:Name>IVA</cbc:Name>
        </cac:TaxScheme>
      </cac:TaxCategory>
    </cac:TaxSubtotal>
  </cac:TaxTotal>
  <cac:LegalMonetaryTotal>
    <cbc:LineExtensionAmount currencyID="COP">{NET}</cbc:LineExtensionAmount>
    <cbc:PayableAmount currencyID="COP">{TOTAL}</cbc:PayableAmount>
  </cac:LegalMonetaryTotal>
</{root}>
"""


def invoice(number: str, hashed: str | None = None) -> str:
    return document("Invoice", number, "DEMO", code(hashed or number, KEY), "CUFE-SHA384")


def credit_note(number: str, prefix: str) -> str:
    return document("CreditNote", number, prefix, code(number, PIN), "CUDE-SHA384")


SAMPLES = {
    "invoice-valid": invoice("DEMO1001"),
    "invoice-fad05b": invoice("DEMO15"),
    "invoice-fad06": invoice("DEMO1001", hashed="1001"),
    "credit-note-valid": credit_note("NCD1001", "NCD"),
    "credit-note-caj50": credit_note("NCD1001", "DEMO"),
}

for name, xml in SAMPLES.items():
    (OUT / f"{name}.xml").write_text(xml, encoding="utf-8", newline="\n")
