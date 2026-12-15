
# Bank Transfer Status Webhook Callback Extension

Bank-transfer-specific webhook payload extension.

*This model accepts additional fields of type object.*

## Structure

`BankTransferStatusWebhookCallbackExtension`

## Fields

| Name | Type | Tags | Description |
|  --- | --- | --- | --- |
| `Data` | [`BankTransferStatusData`](../../doc/models/bank-transfer-status-data.md) | Optional | Data payload for `bank_transfer_status_updated` webhook events. Contains the bank transfer extension fields inlined alongside amount and metadata. |
| `AdditionalProperties` | `object this[string key]` | Optional | - |

## Example

```csharp
using System.Globalization;
using UnivaPay.Models;
using UnivaPay.Models.Containers;

BankTransferStatusWebhookCallbackExtension bankTransferStatusWebhookCallbackExtension = new BankTransferStatusWebhookCallbackExtension
{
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

