
# Transaction History Service Provider

The processor or service provider that handled the payment.

## Enumeration

`TransactionHistoryServiceProvider`

## Fields

| Name |
|  --- |
| `Credit` |
| `Convenience` |
| `BankTransfer` |
| `Paidy` |
| `PayPay` |
| `Alipay` |
| `WeChat` |
| `Docomo` |
| `Test` |

## Example

```csharp
using UnivaPay.Models;

TransactionHistoryServiceProvider transactionHistoryServiceProvider = TransactionHistoryServiceProvider.BankTransfer;
```

