# DialogEvent

## Description

`DialogEvent` represents an event that occurs during dialog execution. It contains information about the event type, the affected dialog and optional additional data.

## Properties

- **EventType** (DialogEventType, readonly): Event type (OnDialogStart, OnDialogEnd, OnOptionSelected, OnOptionValidated, OnStateChanged).
- **DialogId** (string, readonly): ID of the dialog associated with the event.
- **Data** (object): Additional event data (optional).
- **IsHandled** (bool): Indicates whether the event has been processed.

## Methods

### Constructor
```csharp
public DialogEvent(DialogEventType eventType, string dialogId)
```

```csharp
var dialogStartEvent = new DialogEvent(DialogEventType.OnDialogStart, "intro");
var optionSelectEvent = new DialogEvent(DialogEventType.OnOptionSelected, "intro")
{
    Data = selectedOption
};
```

## Event Types

- **OnDialogStart**: Fires when a dialog starts
- **OnDialogEnd**: Fires when a dialog ends
- **OnOptionSelected**: Fires when an option is selected
- **OnOptionValidated**: Fires when an option is validated
- **OnStateChanged**: Fires when the dialog state changes

## Usage Example

```csharp
var dialogEvent = new DialogEvent(DialogEventType.OnOptionSelected, "mainDialog")
{
    Data = new { selectedIndex = 0, selectedOption = option },
    IsHandled = false
};

if (dialogEvent.EventType == DialogEventType.OnOptionSelected)
{
    Console.WriteLine($"Option selected in: {dialogEvent.DialogId}");
    dialogEvent.IsHandled = true;
}
```

## Relationships

- Published by: `DialogEventPublisher`
- Observed by: `IDialogEventObserver`
- References: `DialogEventType`
