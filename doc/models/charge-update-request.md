
# Charge Update Request

Request payload for updating charge metadata.

*This model accepts additional fields of type object.*

## Structure

`ChargeUpdateRequest`

## Fields

| Name | Type | Tags | Description |
|  --- | --- | --- | --- |
| `Metadata` | [`GenericMetadata`](../../doc/models/generic-metadata.md) | Optional | A free-form dictionary for custom metadata (for example `order_id`). Values that look like numbers may be returned as numbers, even when sent as strings, so read every value as `GenericMetadataValue`. |
| `AdditionalProperties` | `object this[string key]` | Optional | - |

## Example

```csharp
using UnivaPay.Models;
using UnivaPay.Models.Containers;

ChargeUpdateRequest chargeUpdateRequest = new ChargeUpdateRequest
{
    Metadata = new GenericMetadata
    {
        OrderId = GenericMetadataValue.FromString("12347"),
    },
};
```

