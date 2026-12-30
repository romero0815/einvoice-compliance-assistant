# Rules

"Verified" means that a person compared the rule with the current DIAN technical annex.

## Implemented

| Code | Document | Checks | Needs | Verified |
|---|---|---|---|---|
| FAD05b | Invoice | The number is not below the range start | XML | No |
| FAD06 | Invoice | The CUFE matches the document | XML, technical key | Formula only, with the official example |
| CAJ50 | Credit note | The number uses the declared prefix | XML | No |

### Limits

- **FAD05b** trusts the range written in the XML. DIAN compares it with its own records.
- **FAD06** reads the amount before taxes from `LineExtensionAmount`, the total from `PayableAmount`
  and the taxes from the header `TaxTotal` elements. Confirm this mapping in the annex.
- **CAJ50** is based on a rejection seen in the test environment. Confirm its exact wording and scope.

## Backlog

| Code | Problem | Needs |
|---|---|---|
| CAB27b | Wrong software security code in a credit note | XML, synthetic PIN |
| CAD06 | Wrong CUDE | XML, synthetic PIN |
| ZB01 | The XML does not follow the schema | Official XSD files |
| FAD05e | The number does not exist for the authorization | Simulated catalog |
| FAB24b | Wrong software identifier | Simulated catalog |
| CBG04a | The referenced invoice does not exist | Simulated catalog |
| ZE02 | Invalid signature | Test certificate |
