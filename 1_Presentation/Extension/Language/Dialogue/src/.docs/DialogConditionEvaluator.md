# DialogConditionEvaluator

## Description

`DialogConditionEvaluator` evaluates dialog conditions against a context. It supports individual evaluation, AND (all must be met) and OR (at least one must be met).

## Methods

### EvaluateCondition(IDialogCondition condition, DialogContext context)
Evaluates a single condition.

**Parameters:**
- `condition`: Condition to evaluate
- `context`: The dialog context

**Returns:** true if the condition is met, false otherwise.

```csharp
var evaluator = new DialogConditionEvaluator();
var condition = new LambdaDialogCondition(ctx => ctx.GetVariable("hasKey") as bool? ?? false);
var context = new DialogContext("dialog1");

bool isTrue = evaluator.EvaluateCondition(condition, context);
```

### EvaluateAll(IEnumerable<IDialogCondition> conditions, DialogContext context)
Evaluates multiple conditions with AND logic (all must be met).

**Parameters:**
- `conditions`: Collection of conditions
- `context`: The dialog context

**Returns:** true if ALL conditions are met.

```csharp
var evaluator = new DialogConditionEvaluator();
var conditions = new List<IDialogCondition>
{
    new LambdaDialogCondition(ctx => (ctx.GetVariable("level") as int? ?? 0) >= 5),
    new LambdaDialogCondition(ctx => (ctx.GetVariable("hasQuest") as bool? ?? false) == true)
};
var context = new DialogContext("dialog1");
context.SetVariable("level", 6);
context.SetVariable("hasQuest", true);

bool allTrue = evaluator.EvaluateAll(conditions, context); // true
```

### EvaluateAny(IEnumerable<IDialogCondition> conditions, DialogContext context)
Evaluates multiple conditions with OR logic (at least one must be met).

**Parameters:**
- `conditions`: Collection of conditions
- `context`: The dialog context

**Returns:** true if AT LEAST ONE condition is met.

```csharp
var evaluator = new DialogConditionEvaluator();
var conditions = new List<IDialogCondition>
{
    new LambdaDialogCondition(ctx => (ctx.GetVariable("isAdmin") as bool? ?? false)),
    new LambdaDialogCondition(ctx => (ctx.GetVariable("isPremium") as bool? ?? false))
};
var context = new DialogContext("dialog1");
context.SetVariable("isAdmin", false);
context.SetVariable("isPremium", true);

bool anyTrue = evaluator.EvaluateAny(conditions, context); // true
```

## Complete Example

```csharp
var evaluator = new DialogConditionEvaluator();
var context = new DialogContext("mainDialog");
context.SetVariable("playerLevel", 10);
context.SetVariable("hasCompletedQuest", true);

var option = new DialogOption("Advanced option", () => { });

var levelCondition = new LambdaDialogCondition(ctx => 
    (ctx.GetVariable<int>("playerLevel") >= 10)
);

var questCondition = new LambdaDialogCondition(ctx => 
    ctx.GetVariable<bool>("hasCompletedQuest")
);

option.AddCondition(levelCondition);
option.AddCondition(questCondition);

bool isAvailable = evaluator.EvaluateAll(option.Conditions, context); // true
```

## Relationships

- Uses: `IDialogCondition`
- Used by: `DialogManager`
