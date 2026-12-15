
# Subscription Three Ds Mode

3-D Secure authentication mode applied to the subscription's payments. `provided` indicates externally supplied MPI authentication data was used.

## Enumeration

`SubscriptionThreeDsMode`

## Fields

| Name |
|  --- |
| `Normal` |
| `Require` |
| `Force` |
| `Skip` |
| `IfAvailable` |
| `Provided` |

## Example

```csharp
using UnivaPay.Models;

SubscriptionThreeDsMode subscriptionThreeDsMode = SubscriptionThreeDsMode.IfAvailable;
```

