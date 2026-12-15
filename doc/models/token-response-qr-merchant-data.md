
# Token Response Qr Merchant Data

Token Response Qr Merchant Data schema.

*This model accepts additional fields of type object.*

## Structure

`TokenResponseQrMerchantData`

## Fields

| Name | Type | Tags | Description |
|  --- | --- | --- | --- |
| `QrImageUrl` | `string` | Required | QR code payload for the consumer to scan. |
| `Brand` | `string` | Optional | The QR-MPM brand this code was generated for. |
| `AdditionalProperties` | `object this[string key]` | Optional | - |

## Example

```csharp
using UnivaPay.Models;

TokenResponseQrMerchantData tokenResponseQrMerchantData = new TokenResponseQrMerchantData
{
    QrImageUrl = "71001234567890202604141200450",
    Brand = "pay_pay_merchant",
};
```

