# DialogEventType

## Description

`DialogEventType` is an enumeration that defines the different types of events that can occur during dialog execution.

## Values

| Value | Code | Description |
|-------|--------|-------------|
| **OnDialogStart** | 0 | Fires when a dialog begins |
| **OnDialogEnd** | 1 | Fires when a dialog ends |
| **OnOptionSelected** | 2 | Fires when an option is selected |
| **OnOptionValidated** | 3 | Fires when an option is validated |
| **OnStateChanged** | 4 | Fires when the dialog state changes |

## Usage Example

```csharp
switch (dialogEvent.EventType)
{
    case DialogEventType.OnDialogStart:
        Console.WriteLine("Dialog started");
        break;
    case DialogEventType.OnDialogEnd:
        Console.WriteLine("Dialog ended");
        break;
    case DialogEventType.OnOptionSelected:
        Console.WriteLine("Option selected");
        break;
    case DialogEventType.OnStateChanged:
        Console.WriteLine("State changed");
        break;
}
```

## Relationships

- Used by: `DialogEvent`
- Observed by: `IDialogEventObserver`
- Produced by: `DialogManager`
