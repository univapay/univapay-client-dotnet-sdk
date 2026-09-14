
# Generic Metadata Array Item

An element of an array-valued metadata property: a string, number, boolean, or null. Nested objects and nested arrays are not allowed.

## Class Name

`GenericMetadataArrayItem`

## Cases

| Type | Factory Method |
|  --- | --- |
| `string` | GenericMetadataArrayItem.FromString(string mString) |
| `int` | GenericMetadataArrayItem.FromNumber(int number) |
| `double` | GenericMetadataArrayItem.FromPrecision(double precision) |
| `bool` | GenericMetadataArrayItem.FromBoolean(bool boolean) |

## string

### Initialization Code

#### Example

```csharp
GenericMetadataArrayItem value = GenericMetadataArrayItem.FromString("sale");
```

## int

### Initialization Code

#### Example

```csharp
GenericMetadataArrayItem value = GenericMetadataArrayItem.FromNumber(10);
```

## double

### Initialization Code

#### Example

```csharp
GenericMetadataArrayItem value = GenericMetadataArrayItem.FromPrecision(10.5);
```

## bool

### Initialization Code

#### Example

```csharp
GenericMetadataArrayItem value = GenericMetadataArrayItem.FromBoolean(true);
```

