
# Transaction Token Create Metadata Props

Alias of GenericMetadataValue, retained because this schema name is part of the published SDK surface. Do not narrow it — see GenericMetadataValue for the contract.

## Class Name

`TransactionTokenCreateMetadataProps`

## Cases

| Type | Factory Method |
|  --- | --- |
| `string` | TransactionTokenCreateMetadataProps.FromString(string mString) |
| `int` | TransactionTokenCreateMetadataProps.FromNumber(int number) |
| `double` | TransactionTokenCreateMetadataProps.FromPrecision(double precision) |
| `bool` | TransactionTokenCreateMetadataProps.FromBoolean(bool boolean) |
| [`List<GenericMetadataArrayItem>`](../../../doc/models/containers/generic-metadata-array-item.md) | TransactionTokenCreateMetadataProps.FromListOfGenericMetadataArrayItem(List<GenericMetadataArrayItem> listOfGenericMetadataArrayItem) |

## string

### Initialization Code

#### Example

```csharp
TransactionTokenCreateMetadataProps value = TransactionTokenCreateMetadataProps.FromString("sale");
```

## int

### Initialization Code

#### Example

```csharp
TransactionTokenCreateMetadataProps value = TransactionTokenCreateMetadataProps.FromNumber(10);
```

## double

### Initialization Code

#### Example

```csharp
TransactionTokenCreateMetadataProps value = TransactionTokenCreateMetadataProps.FromPrecision(10.5);
```

## bool

### Initialization Code

#### Example

```csharp
TransactionTokenCreateMetadataProps value = TransactionTokenCreateMetadataProps.FromBoolean(true);
```

## List<GenericMetadataArrayItem>

### Initialization Code

#### Example

```csharp
TransactionTokenCreateMetadataProps value = TransactionTokenCreateMetadataProps.FromListOfGenericMetadataArrayItem(
    new List<GenericMetadataArrayItem>
    {
        GenericMetadataArrayItem.FromString("sale"),
        GenericMetadataArrayItem.FromString("promo"),
    }
);
```

