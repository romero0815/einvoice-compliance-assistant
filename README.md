# E-Invoice Compliance Assistant

[Colombian electronic invoices](https://www.dian.gov.co/) are rejected with short codes such as `FAD06`.
This project checks a document, finds the cause of the rejection and says how to fix it.

## Status

| Phase | Scope | State |
|---|---|---|
| 1 | Validation API, tests, CI | In progress: 3 of 10 rules |
| 2 | AI explanations with cited rules, evaluation suite | Planned |
| 3 | Azure deployment with Bicep and OIDC | Planned |
| 4 | Angular UI | Planned |

## How it works

```mermaid
flowchart LR
  Client -->|XML| API[.NET 10 API]
  API --> Parser[UBL parser]
  Parser --> Rules[Deterministic rules]
  Rules --> Report[Validation report]
  Report -.->|phase 2| Agent[AI explanation with citations]
```

Code decides if a document is valid. The language model will only explain the result
([ADR 0001](docs/decisions/0001-model-never-calculates-cufe.md)).

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test
dotnet run --project src/EInvoice.Api
```

In another terminal:

```bash
curl -H "Content-Type: application/xml" \
  --data-binary @samples/invoice-fad06.xml \
  http://localhost:5080/api/v1/validations
```

Part of the response:

```json
{
  "code": "FAD06",
  "status": "Failed",
  "message": "The CUFE does not match the document.",
  "hint": "The CUFE was calculated without the prefix. Use prefix + consecutive number."
}
```

A rule that lacks the data it needs returns `NotEvaluated`. It is never reported as a pass.

## Rules

See [docs/rules.md](docs/rules.md) for the implemented rules, their limits and the backlog.

## Data and security

- All samples are synthetic. Never commit real invoices, certificates, PINs or technical keys.
- Set real technical keys with user secrets or environment variables:
  `TechnicalKeys__<authorization number>`.
- XML with a DTD is rejected, and documents are limited to 1 MB.
- The API has no authentication yet. Do not expose it publicly.

This is an independent project. It is not affiliated with DIAN, and passing these rules does not mean DIAN will accept a document.
