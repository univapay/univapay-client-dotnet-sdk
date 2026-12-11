
# Webhook Trigger

Event type that triggers a webhook notification.

## Enumeration

`WebhookTrigger`

## Fields

| Name | Description |
|  --- | --- |
| `TokenCreated` | `token_created` event. |
| `TokenUpdated` | `token_updated` event. |
| `TokenThreeDSUpdated` | `token_three_ds_updated` event. |
| `TokenCvvAuthUpdated` | `token_cvv_auth_updated` event. |
| `TokenCvvAuthCheckUpdated` | `token_cvv_auth_check_updated` event. |
| `TokenReplaced` | `token_replaced` event. |
| `ChargeUpdated` | `charge_updated` event. |
| `ChargeFinished` | `charge_finished` event. |
| `RefundFinished` | `refund_finished` event. |
| `CancelFinished` | `cancel_finished` event. |
| `CustomsDeclarationFinished` | `customs_declaration_finished` event. |
| `RecurringTokenDeleted` | `recurring_token_deleted` event. |
| `BankTransferStatusUpdated` | `bank_transfer_status_updated` event. |
| `SubscriptionCreated` | `subscription_created` event. |
| `SubscriptionPayment` | `subscription_payment` event. |
| `SubscriptionCompleted` | `subscription_completed` event. |
| `SubscriptionFailure` | `subscription_failure` event. |
| `SubscriptionCanceled` | `subscription_canceled` event. |
| `SubscriptionSuspended` | `subscription_suspended` event. |

## Example

```csharp
using UnivaPay.Models;

WebhookTrigger webhookTrigger = WebhookTrigger.BankTransferStatusUpdated;
```

