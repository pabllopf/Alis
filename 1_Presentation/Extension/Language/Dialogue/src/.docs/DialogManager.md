# DialogManager

## Description

`DialogManager` is the main class that manages the entire dialog system. It unifies basic and advanced functionality to display dialogs, maintain state, evaluate conditions, execute actions and notify events.

## Properties

- **CurrentState** (DialogStateType): Current state of the running dialog (Idle, Running, Paused, Completed).

## Methods

### Basic Management

#### AddDialog(Dialog dialog)
Adds a dialog to the manager.

```csharp
var manager = new DialogManager();
var dialog = new Dialog("intro", "Game introduction");
manager.AddDialog(dialog);
```

#### GetDialog(string id)
Gets a dialog by ID.

```csharp
var dialog = manager.GetDialog("intro");
```

#### ShowDialog(string id)
Shows a dialog in simple mode (console input).

```csharp
manager.ShowDialog("intro");
```

### Advanced State Management

#### StartDialog(string dialogId)
Starts a dialog in advanced mode with a state machine.

```csharp
manager.StartDialog("intro");
```

#### PauseDialog()
Pauses the current dialog.

```csharp
manager.PauseDialog();
```

#### ResumeDialog()
Resumes a paused dialog.

```csharp
manager.ResumeDialog();
```

#### EndDialog()
Ends the current dialog.

```csharp
manager.EndDialog();
```

### Option Management

#### SelectOption(int optionIndex)
Selects an option from the current dialog, evaluating conditions and executing actions.

```csharp
manager.SelectOption(0);
```

#### GetAvailableOptions()
Gets the available options that meet their conditions.

```csharp
var options = manager.GetAvailableOptions();
foreach (var option in options)
{
    Console.WriteLine(option.Text);
}
```

### Context Management

#### SetContextVariable(string key, object value)
Stores a variable in the dialog context.

```csharp
manager.SetContextVariable("playerName", "Hero");
manager.SetContextVariable("level", 5);
```

#### GetContextVariable(string key)
Gets a variable from the context.

```csharp
var name = manager.GetContextVariable("playerName");
```

#### GetCurrentDialog()
Gets the currently running dialog.

```csharp
var current = manager.GetCurrentDialog();
```

### Observer Management

#### RegisterObserver(IDialogEventObserver observer)
Registers an observer to receive dialog events.

```csharp
var observer = new MyDialogObserver();
manager.RegisterObserver(observer);
```

#### UnregisterObserver(IDialogEventObserver observer)
Unregisters an observer.

```csharp
manager.UnregisterObserver(observer);
```

## Complete Example

```csharp
var manager = new DialogManager();

var intro = new Dialog("intro", "Welcome to the game");
intro.AddOption(new DialogOption("Play", () => Console.WriteLine("Playing!")));
intro.AddOption(new DialogOption("Quit", () => Console.WriteLine("Goodbye!")));

manager.AddDialog(intro);

manager.RegisterObserver(new MyObserver());

manager.StartDialog("intro");

manager.SelectOption(0);

manager.EndDialog();
```

## Dialog States

- **Idle**: No active dialog
- **Running**: Active dialog
- **Paused**: Paused dialog
- **Completed**: Finished dialog

## Relationships

- Manages: `Dialog`, `DialogOption`, `DialogContext`
- Uses: `DialogEventPublisher`, `DialogConditionEvaluator`, `DialogActionExecutor`
- Notifies: `IDialogEventObserver`
