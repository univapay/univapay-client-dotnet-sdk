
# Token Event

Event type discriminator — `token_created`, `token_updated`, `token_three_ds_updated`, `token_cvv_auth_updated`, `token_cvv_auth_check_updated`, `token_replaced`, or `recurring_token_deleted`.

## Enumeration

`TokenEvent`

## Fields

| Name | Description |
|  --- | --- |
| `TokenCreated` | `token_created` event. |
| `TokenUpdated` | `token_updated` event. |
| `TokenThreeDSUpdated` | `token_three_ds_updated` event. |
| `TokenCvvAuthUpdated` | `token_cvv_auth_updated` event. |
| `TokenCvvAuthCheckUpdated` | `token_cvv_auth_check_updated` event. |
| `TokenReplaced` | `token_replaced` event. |
| `RecurringTokenDeleted` | `recurring_token_deleted` event. |

## Example

```csharp
using UnivaPay.Models;

TokenEvent tokenEvent = TokenEvent.TokenThreeDSUpdated;
```

