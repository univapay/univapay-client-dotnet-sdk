
# Transaction Token Metadata Additional Properties

Alias of GenericMetadataValue, retained because this schema name is part of the published SDK surface. Do not narrow it — see GenericMetadataValue for the contract.

## Class Name

`TransactionTokenMetadataAdditionalProperties`

## Cases

| Type | Factory Method |
|  --- | --- |
| `string` | TransactionTokenMetadataAdditionalProperties.FromString(string mString) |
| `int` | TransactionTokenMetadataAdditionalProperties.FromNumber(int number) |
| `double` | TransactionTokenMetadataAdditionalProperties.FromPrecision(double precision) |
| `bool` | TransactionTokenMetadataAdditionalProperties.FromBoolean(bool boolean) |
| [`List<GenericMetadataArrayItem>`](../../../doc/models/containers/generic-metadata-array-item.md) | TransactionTokenMetadataAdditionalProperties.FromListOfGenericMetadataArrayItem(List<GenericMetadataArrayItem> listOfGenericMetadataArrayItem) |

## string

### Initialization Code

#### Example

```csharp
TransactionTokenMetadataAdditionalProperties value = TransactionTokenMetadataAdditionalProperties.FromString("sale");
```

## int

### Initialization Code

#### Example

```csharp
TransactionTokenMetadataAdditionalProperties value = TransactionTokenMetadataAdditionalProperties.FromNumber(10);
```

## double

### Initialization Code

#### Example

```csharp
TransactionTokenMetadataAdditionalProperties value = TransactionTokenMetadataAdditionalProperties.FromPrecision(10.5);
```

## bool

### Initialization Code

#### Example

```csharp
TransactionTokenMetadataAdditionalProperties value = TransactionTokenMetadataAdditionalProperties.FromBoolean(true);
```

## List<GenericMetadataArrayItem>

### Initialization Code

#### Example

```csharp
TransactionTokenMetadataAdditionalProperties value = TransactionTokenMetadataAdditionalProperties.FromListOfGenericMetadataArrayItem(
    new List<GenericMetadataArrayItem>
    {
        GenericMetadataArrayItem.FromString("sale"),
        GenericMetadataArrayItem.FromString("promo"),
    }
);
```

