# IDialogCondition

## Description

`IDialogCondition` is an interface that defines the contract for evaluable conditions in a dialog. It allows defining flexible conditional logic to control the visibility and availability of dialog options.

## Interface

```csharp
public interface IDialogCondition
{
    bool Evaluate(DialogContext context);
}
```

## Methods

### Evaluate(DialogContext context)
Evaluates the condition against the given context.

**Parameters:**
- `context`: The dialog context

**Returns:** true if the condition is met, false otherwise.

```csharp
bool result = condition.Evaluate(context);
```

## Implementations

### LambdaDialogCondition
Condition based on a lambda expression.

```csharp
var condition = new LambdaDialogCondition(ctx => 
    (ctx.GetVariable("playerLevel") as int? ?? 0) >= 10
);
```

### Custom Implementation

```csharp
public class ItemCondition : IDialogCondition
{
    internal readonly string _itemId;
    internal readonly int _requiredQuantity;

    public ItemCondition(string itemId, int requiredQuantity = 1)
    {
        _itemId = itemId;
        _requiredQuantity = requiredQuantity;
    }

    public bool Evaluate(DialogContext context)
    {
        if (context == null) return false;
        
        var inventory = context.GetVariable<List<string>>("inventory") ?? new List<string>();
        int count = inventory.Count(item => item == _itemId);
        
        return count >= _requiredQuantity;
    }
}

var condition = new ItemCondition("sword", 1);
option.AddCondition(condition);
```

### Complete Example with Multiple Conditions

```csharp
var levelCondition = new LambdaDialogCondition(ctx =>
{
    int level = ctx.GetVariable<int>("playerLevel");
    return level >= 5;
});

var tutorialCondition = new LambdaDialogCondition(ctx =>
{
    return ctx.GetVariable<bool>("completedTutorial");
});

var option = new DialogOption("Advanced mission", () => 
{
    Console.WriteLine("Starting advanced mission");
});

option.AddCondition(levelCondition);
option.AddCondition(tutorialCondition);

```

## Evaluation in DialogManager

```csharp
var manager = new DialogManager();
var dialog = new Dialog("quest", "Quest panel");
dialog.AddOption(optionWithConditions);
manager.AddDialog(dialog);
manager.StartDialog("quest");

var availableOptions = manager.GetAvailableOptions();
```

## Strategy Pattern

This interface lets you encapsulate different condition evaluation strategies, making the code more flexible and extensible without modifying existing code.

## Relationships

- Used by: `DialogOption`, `DialogConditionEvaluator`, `DialogManager`
- Implemented by: `LambdaDialogCondition` and custom conditions
