# DialogStateType

## Description

`DialogStateType` is an enumeration that defines the different states a dialog can be in during its lifecycle.

## Values

| Value | Code | Description |
|-------|--------|-------------|
| **Idle** | 0 | No active dialog |
| **Running** | 1 | The dialog is active and running |
| **Paused** | 2 | The dialog is paused but not finished |
| **Completed** | 3 | The dialog has finished |

## State Transitions

```
Idle → Running → Paused → Running → Completed
  ↓
  └─────→ Completed (direct)
```

## Usage Example

```csharp
var manager = new DialogManager();
var dialog = new Dialog("intro", "Introduction");
manager.AddDialog(dialog);

Console.WriteLine(manager.CurrentState); // Idle

manager.StartDialog("intro");
Console.WriteLine(manager.CurrentState); // Running

manager.PauseDialog();
Console.WriteLine(manager.CurrentState); // Paused

manager.ResumeDialog();
Console.WriteLine(manager.CurrentState); // Running

manager.EndDialog();
Console.WriteLine(manager.CurrentState); // Completed
```

## Relationships

- Used by: `DialogContext`, `DialogManager`
- Contained in: `DialogEvent` (as Data)
