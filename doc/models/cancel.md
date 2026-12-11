
# Cancel

Represents a cancellation request for a charge.

*This model accepts additional fields of type object.*

## Structure

`Cancel`

## Fields

| Name | Type | Tags | Description |
|  --- | --- | --- | --- |
| `Id` | `Guid?` | Optional | Unique identifier for the cancel. |
| `ChargeId` | `Guid?` | Optional | ID of the charge this cancel is associated with. |
| `StoreId` | `Guid?` | Optional | ID of the store. |
| `Status` | [`CancelStatus?`](../../doc/models/cancel-status.md) | Optional | Current status of the cancel operation. |
| `Error` | [`PaymentError`](../../doc/models/payment-error.md) | Optional | Payment error details, or null if successful. |
| `Metadata` | [`GenericMetadata`](../../doc/models/generic-metadata.md) | Optional | A free-form dictionary for custom metadata (for example `order_id`). Reserved keys: `univapay-name` (consumer name) and `univapay-phone-number` (consumer phone number), passed to payment processors that require them (e.g., konbini, bank transfer). Values that look like numbers may be returned as numbers, even when sent as strings, so read every value as `GenericMetadataValue`. |
| `Mode` | [`ChargeMode?`](../../doc/models/charge-mode.md) | Optional | Charge Mode schema. |
| `Reason` | [`CancelReason?`](../../doc/models/cancel-reason.md) | Optional | Reason for the cancel, or `null` when none is recorded. Cancels created through the API have no reason. |
| `CreatedOn` | `DateTime?` | Optional | Timestamp when the cancel was created. |
| `UpdatedOn` | `DateTime?` | Optional | Timestamp when the cancel was last updated. |
| `AdditionalProperties` | `object this[string key]` | Optional | - |

## Example

```csharp
using System.Globalization;
using UnivaPay.Models;
using UnivaPay.Models.Containers;
using UnivaPay.Utilities;

Cancel cancel = new Cancel
{
    Id = new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"),
    ChargeId = new Guid("6efb4e5c-690a-40f3-a4f1-0e19c5f84e98"),
    StoreId = new Guid("76cf4a64-02bc-4cb3-9a28-74622e5928a1"),
    Status = CancelStatus.Pending,
    Error = new PaymentError
    {
        Code = 301,
        Message = "Card number error.",
        Detail = "The provided card number failed validation.",
        ["exampleAdditionalProperty"] = ApiHelper.JsonDeserialize<object>("{\"key1\":\"val1\",\"key2\":\"val2\"}"),
    },
    Metadata = new GenericMetadata
    {
        OrderId = GenericMetadataValue.FromString("12345"),
        UnivapayName = GenericMetadataValue.FromString("String9"),
        UnivapayPhoneNumber = GenericMetadataValue.FromString("String3"),
        ["exampleAdditionalProperty"] = GenericMetadataValue.FromString("String4"),
    },
    Mode = ChargeMode.Live,
    Reason = CancelReason.Expired,
    CreatedOn = DateTime.ParseExact("2026-04-09T07:35:50.000000Z", "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFK",
        provider: CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind),
    UpdatedOn = DateTime.ParseExact("2026-04-09T07:36:00.000000Z", "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFK",
        provider: CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind),
    ["exampleAdditionalProperty"] = ApiHelper.JsonDeserialize<object>("{\"key1\":\"val1\",\"key2\":\"val2\"}"),
};
```

