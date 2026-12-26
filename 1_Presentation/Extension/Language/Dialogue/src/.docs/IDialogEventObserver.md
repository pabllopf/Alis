# IDialogEventObserver

## Description

`IDialogEventObserver` is an interface that defines the contract for dialog event observers. It implements the Observer pattern, allowing multiple components to react to dialog events.

## Interface

```csharp
public interface IDialogEventObserver
{
    void OnDialogEvent(DialogEvent dialogEvent);
}
```

## Methods

### OnDialogEvent(DialogEvent dialogEvent)
Called when a dialog event occurs.

**Parameters:**
- `dialogEvent`: Dialog event that occurred

```csharp
public void OnDialogEvent(DialogEvent dialogEvent)
{
    if (dialogEvent.EventType == DialogEventType.OnDialogStart)
    {
        Console.WriteLine($"Dialog started: {dialogEvent.DialogId}");
    }
}
```

## Implementation

### Basic Example

```csharp
public class SimpleDialogObserver : IDialogEventObserver
{
    public void OnDialogEvent(DialogEvent dialogEvent)
    {
        Console.WriteLine($"Event: {dialogEvent.EventType}");
        Console.WriteLine($"Dialog: {dialogEvent.DialogId}");
    }
}

var observer = new SimpleDialogObserver();
var manager = new DialogManager();
manager.RegisterObserver(observer);
```

### Advanced Example

```csharp
public class LoggingDialogObserver : IDialogEventObserver
{
    internal readonly Logger _logger;

    public LoggingDialogObserver(Logger logger)
    {
        _logger = logger;
    }

    public void OnDialogEvent(DialogEvent dialogEvent)
    {
        switch (dialogEvent.EventType)
        {
            case DialogEventType.OnDialogStart:
                _logger.Info($"Dialog started: {dialogEvent.DialogId}");
                break;

            case DialogEventType.OnDialogEnd:
                _logger.Info($"Dialog ended: {dialogEvent.DialogId}");
                break;

            case DialogEventType.OnOptionSelected:
                var option = dialogEvent.Data as DialogOption;
                _logger.Info($"Option selected: {option?.Text}");
                break;

            case DialogEventType.OnStateChanged:
                var state = dialogEvent.Data as DialogStateType?;
                _logger.Info($"State changed to: {state}");
                break;
        }
    }
}

var logger = new Logger("dialog.log");
var observer = new LoggingDialogObserver(logger);
manager.RegisterObserver(observer);
```

### Observer with Statistics

```csharp
public class StatisticsDialogObserver : IDialogEventObserver
{
    public int DialogsStarted { get; private set; }
    public int DialogsEnded { get; private set; }
    public int OptionsSelected { get; private set; }

    public void OnDialogEvent(DialogEvent dialogEvent)
    {
        switch (dialogEvent.EventType)
        {
            case DialogEventType.OnDialogStart:
                DialogsStarted++;
                break;
            case DialogEventType.OnDialogEnd:
                DialogsEnded++;
                break;
            case DialogEventType.OnOptionSelected:
                OptionsSelected++;
                break;
        }
    }

    public void PrintStatistics()
    {
        Console.WriteLine($"Dialogs started: {DialogsStarted}");
        Console.WriteLine($"Dialogs ended: {DialogsEnded}");
        Console.WriteLine($"Options selected: {OptionsSelected}");
    }
}

var stats = new StatisticsDialogObserver();
manager.RegisterObserver(stats);
stats.PrintStatistics();
```

## Observer Pattern

This interface implements the Observer pattern, allowing:
- **Decoupling**: Observers do not need to know the publisher
- **Flexibility**: Multiple observers can react to the same event
- **Extensibility**: New observers can be added without changing existing code

## Relationships

- Published by: `DialogEventPublisher`
- Notified by: `DialogManager`
- Receives: `DialogEvent`
