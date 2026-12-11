
# Webhook Active Filter

Filter webhooks by active status. A webhook stopped after failed deliveries is `inactive`.

## Enumeration

`WebhookActiveFilter`

## Fields

| Name |
|  --- |
| `Active` |
| `Inactive` |
| `All` |

## Example

```csharp
using UnivaPay.Models;

WebhookActiveFilter webhookActiveFilter = WebhookActiveFilter.Active;
```

