
# Transaction Token Update Request

Request payload for updating a transaction token.

*This model accepts additional fields of type object.*

## Structure

`TransactionTokenUpdateRequest`

## Fields

| Name | Type | Tags | Description |
|  --- | --- | --- | --- |
| `Email` | `string` | Optional | Customer email address. |
| `Metadata` | [`GenericMetadata`](../../doc/models/generic-metadata.md) | Optional | A free-form dictionary for custom metadata (for example `order_id`). Reserved keys: `univapay-name` (consumer name) and `univapay-phone-number` (consumer phone number), passed to payment processors that require them (e.g., konbini, bank transfer). Values that look like numbers may be returned as numbers, even when sent as strings, so read every value as `GenericMetadataValue`. |
| `Data` | [`TransactionTokenUpdateRequestData`](../../doc/models/transaction-token-update-request-data.md) | Optional | Transaction Token Update Request Data schema. |
| `AdditionalProperties` | `object this[string key]` | Optional | - |

## Example

```csharp
using UnivaPay.Models;
using UnivaPay.Models.Containers;

TransactionTokenUpdateRequest transactionTokenUpdateRequest = new TransactionTokenUpdateRequest
{
    Email = "new_email@test.com",
    Metadata = new GenericMetadata
    {
        OrderId = GenericMetadataValue.FromString("12345"),
    },
    Data = new TransactionTokenUpdateRequestData
    {
        Cvv = "123",
        Cardholder = "TARO YAMADA",
        ExpMonth = 12,
        ExpYear = 2028,
    },
};
```

