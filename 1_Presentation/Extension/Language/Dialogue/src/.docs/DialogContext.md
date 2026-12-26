# DialogContext

## Description

`DialogContext` maintains the state and context of a dialog conversation. It stores variables, the history of visited dialogs and the current dialog state.

## Properties

- **DialogId** (string, readonly): Identifier of the current dialog.
- **State** (DialogStateType): Current dialog state (Idle, Running, Paused, Completed).
- **Variables** (Dictionary<string, object>, readonly): Variables stored in the context.
- **VisitedDialogs** (Stack<string>, readonly): History of visited dialogs.

## Methods

### SetVariable(string key, object value)
Stores a variable in the context.

```csharp
context.SetVariable("playerHealth", 100);
context.SetVariable("hasAmulet", true);
```

### GetVariable(string key)
Gets a variable from the context.

```csharp
var health = context.GetVariable("playerHealth");
```

### GetVariable<T>(string key)
Gets a variable with type casting.

```csharp
int health = context.GetVariable<int>("playerHealth");
bool hasAmulet = context.GetVariable<bool>("hasAmulet");
```

### HasVariable(string key)
Checks whether a variable exists.

```csharp
if (context.HasVariable("playerHealth"))
{
    Console.WriteLine("Has recorded health");
}
```

### RecordVisit(string dialogId)
Records a visited dialog in the history.

```csharp
context.RecordVisit("intro");
context.RecordVisit("chapter1");
```

### GetLastVisitedDialog()
Gets the last visited dialog.

```csharp
var lastDialog = context.GetLastVisitedDialog();
```

### Clear()
Clears the context (state, variables, history).

```csharp
context.Clear();
```

## Complete Example

```csharp
var context = new DialogContext("mainDialog");

context.SetVariable("playerName", "Hero");
context.SetVariable("experience", 100);
context.SetVariable("inventory", new List<string> { "potion", "torch" });

var name = context.GetVariable<string>("playerName");
var exp = context.GetVariable<int>("experience");

context.RecordVisit("intro");
context.RecordVisit("shop");

Console.WriteLine($"Last dialog: {context.GetLastVisitedDialog()}");

context.State = DialogStateType.Paused;
```

## Use Case

Perfect for keeping persistent data during a dialog conversation, such as player information, inventory, previous decisions, etc.

## Relationships

- Used by: `DialogManager`
- References: `DialogStateType`
