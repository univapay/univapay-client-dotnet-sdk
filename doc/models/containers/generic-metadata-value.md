
# Generic Metadata Value

Allowed values for metadata properties. Values may be a string, number, boolean, null, or an array of any of the above — but not a nested object; the server rejects metadata whose direct property values are JSON objects.

## Class Name

`GenericMetadataValue`

## Cases

| Type | Factory Method |
|  --- | --- |
| `string` | GenericMetadataValue.FromString(string mString) |
| `int` | GenericMetadataValue.FromNumber(int number) |
| `double` | GenericMetadataValue.FromPrecision(double precision) |
| `bool` | GenericMetadataValue.FromBoolean(bool boolean) |
| [`List<GenericMetadataArrayItem>`](../../../doc/models/containers/generic-metadata-array-item.md) | GenericMetadataValue.FromListOfGenericMetadataArrayItem(List<GenericMetadataArrayItem> listOfGenericMetadataArrayItem) |

## string

### Initialization Code

#### Example

```csharp
GenericMetadataValue value = GenericMetadataValue.FromString("sale");
```

## int

### Initialization Code

#### Example

```csharp
GenericMetadataValue value = GenericMetadataValue.FromNumber(10);
```

## double

### Initialization Code

#### Example

```csharp
GenericMetadataValue value = GenericMetadataValue.FromPrecision(10.5);
```

## bool

### Initialization Code

#### Example

```csharp
GenericMetadataValue value = GenericMetadataValue.FromBoolean(true);
```

## List<GenericMetadataArrayItem>

### Initialization Code

#### Example

```csharp
GenericMetadataValue value = GenericMetadataValue.FromListOfGenericMetadataArrayItem(
    new List<GenericMetadataArrayItem>
    {
        GenericMetadataArrayItem.FromString("sale"),
        GenericMetadataArrayItem.FromString("promo"),
    }
);
```

