# DialogOption

## Description

`DialogOption` represents a selectable option in a dialog. It contains the visible text, a callback action, conditions that must be met and dialog actions to execute.

## Properties

- **Text** (string): Text of the option to display.
- **Action** (Action): Callback to execute when the option is selected.
- **Conditions** (List<IDialogCondition>): Conditions that must be met to show/allow the option.
- **DialogActions** (List<IDialogAction>): Dialog actions to execute when the option is selected.

## Methods

### Constructor
```csharp
public DialogOption(string text, Action action)
```

```csharp
var option = new DialogOption("Accept", () => Console.WriteLine("Accepted"));
```

### AddCondition(IDialogCondition condition)
Adds a condition to the option.

```csharp
var condition = new LambdaDialogCondition(ctx => ctx.GetVariable("hasKey") as bool? ?? false);
option.AddCondition(condition);
```

### AddDialogAction(IDialogAction action)
Adds a dialog action to execute.

```csharp
var action = new CallbackDialogAction("action1", () => Console.WriteLine("Action executed"));
option.AddDialogAction(action);
```

## Complete Example

```csharp
var option = new DialogOption(
    "Use health potion", 
    () => Console.WriteLine("Health restored!")
);

option.AddCondition(new LambdaDialogCondition(ctx => 
    (ctx.GetVariable("potions") as int? ?? 0) > 0
));

option.AddDialogAction(new CallbackDialogAction("reducePotions", () => 
{
}));
```

## Condition Evaluation

Options are only shown/allowed if all their conditions are met (AND logic).

## Relationships

- Contained by: `Dialog`
- Uses: `IDialogCondition`, `IDialogAction`
- Managed by: `DialogManager`
