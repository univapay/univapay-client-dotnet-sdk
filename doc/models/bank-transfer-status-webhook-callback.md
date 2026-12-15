
# Bank Transfer Status Webhook Callback

Webhook envelope whose `data` payload is a BankTransferStatusData resource.

*This model accepts additional fields of type object.*

## Structure

`BankTransferStatusWebhookCallback`

## Fields

| Name | Type | Tags | Description |
|  --- | --- | --- | --- |
| `Event` | [`BankTransferEvent?`](../../doc/models/bank-transfer-event.md) | Optional | Event type discriminator — always `bank_transfer_status_updated` for this callback. |
| `Id` | `Guid?` | Optional | Unique ID of this webhook delivery. |
| `CreatedOn` | `DateTime?` | Optional | Timestamp when the event was fired. |
| `Data` | [`BankTransferStatusData`](../../doc/models/bank-transfer-status-data.md) | Optional | Data payload for `bank_transfer_status_updated` webhook events. Contains the bank transfer extension fields inlined alongside amount and metadata. |
| `AdditionalProperties` | `object this[string key]` | Optional | - |

## Example

```csharp
using System.Globalization;
using UnivaPay.Models;
using UnivaPay.Models.Containers;

BankTransferStatusWebhookCallback bankTransferStatusWebhookCallback = new BankTransferStatusWebhookCallback
{
    MEvent = BankTransferEvent.BankTransferStatusUpdated,
    Id = new Guid("11ef0000-0000-4000-8000-000000000001"),
    CreatedOn = DateTime.ParseExact("2026-04-09T07:35:50.000000Z", "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFK",
        provider: CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind),
    Data = new BankTransferStatusData
    {
        Id = new Guid("11ef0000-0000-4000-8000-000000000002"),
        ChargeId = new Guid("11ef0000-0000-4000-8000-000000000001"),
        PaymentStatus = BankTransferPaymentStatus.Insufficient,
        LatestDepositDate = DateTime.ParseExact("2026-04-09T07:35:50.000000Z", "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFK",
            provider: CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind),
        CreatedOn = DateTime.ParseExact("2026-04-09T07:35:50.000000Z", "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFK",
            provider: CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind),
        LatestDepositAmount = 600,
        Balance = 400,
        Currency = "JPY",
        Amount = 1000,
        AmountDifference = -400,
        TokenMetadata = new GenericMetadata
        {
            OrderId = GenericMetadataValue.FromString("12345"),
        },
        ChargeMetadata = new GenericMetadata
        {
            OrderId = GenericMetadataValue.FromString("order_12345"),
        },
    },
};
```

