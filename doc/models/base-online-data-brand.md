
# Base Online Data Brand

Base Online Data Brand schema. `data.brand` also accepts Alipay+ regional wallets such as `gcash`, `dana` and `kakaopay`, routed through the `alipay_plus_online` gateway family.

## Enumeration

`BaseOnlineDataBrand`

## Fields

| Name |
|  --- |
| `AlipayOnline` |
| `AlipayPlusOnline` |
| `PayPayOnline` |
| `WeChatOnline` |
| `DBaraiOnline` |
| `AlipayChina` |
| `AlipayHk` |
| `Gcash` |
| `Dana` |
| `Truemoney` |
| `Kakaopay` |
| `Tng` |
| `RabbitLinePay` |
| `Bpi` |
| `Boost` |
| `Tinaba` |
| `NaverPay` |
| `TossPay` |
| `Maya` |
| `GrabSg` |
| `KredivoId` |
| `KPlus` |
| `KaspiKz` |

## Example

```csharp
using UnivaPay.Models;

BaseOnlineDataBrand baseOnlineDataBrand = BaseOnlineDataBrand.AlipayHk;
```

