# LambdaDialogCondition

## Description

`LambdaDialogCondition` is an implementation of `IDialogCondition` that lets you define conditions using lambda expressions. It provides a quick and flexible way to create conditions without creating custom classes.

## Properties

- **Evaluation**: Performed by the provided lambda function

## Methods

### Constructor
```csharp
public LambdaDialogCondition(Func<DialogContext, bool> evaluateFunc)
```

```csharp
var condition = new LambdaDialogCondition(ctx => 
    (ctx.GetVariable("playerLevel") as int? ?? 0) >= 10
);
```

### Evaluate(DialogContext context)
Evaluates the condition using the lambda function.

**Parameters:**
- `context`: The dialog context

**Returns:** Result of the lambda function.

```csharp
bool result = condition.Evaluate(context);
```

## Examples

### Simple Condition

```csharp
var hasKeyCondition = new LambdaDialogCondition(ctx =>
    ctx.GetVariable<bool>("hasKey")
);
```

### Numeric Condition

```csharp
var levelCondition = new LambdaDialogCondition(ctx =>
{
    int level = ctx.GetVariable<int>("playerLevel");
    return level >= 5;
});
```

### Inventory Condition

```csharp
var hasWeaponCondition = new LambdaDialogCondition(ctx =>
{
    var inventory = ctx.GetVariable<List<string>>("inventory") ?? new List<string>();
    return inventory.Contains("sword");
});
```

### Complex Condition

```csharp
var complexCondition = new LambdaDialogCondition(ctx =>
{
    int level = ctx.GetVariable<int>("playerLevel");
    bool hasQuest = ctx.GetVariable<bool>("hasQuest");
    int gold = ctx.GetVariable<int>("gold");

    return level >= 5 && hasQuest && gold >= 100;
});
```

## Usage in Dialogs

```csharp
var manager = new DialogManager();
var dialog = new Dialog("shop", "Weapon shop");

var buyOption = new DialogOption("Buy sword", () =>
{
    Console.WriteLine("Sword purchased!");
});
buyOption.AddCondition(new LambdaDialogCondition(ctx =>
{
    int gold = ctx.GetVariable<int>("gold");
    return gold >= 100;
}));

dialog.AddOption(buyOption);
manager.AddDialog(dialog);
manager.StartDialog("shop");

var available = manager.GetAvailableOptions();
```

## Advantages

- **Clear syntax**: Conditions are easy to understand
- **No additional classes**: No need to create new classes
- **Flexible**: Supports arbitrary logic
- **Concise**: Compact and readable code

## Relationships

- Implements: `IDialogCondition`
- Used by: `DialogOption`, `DialogConditionEvaluator`
