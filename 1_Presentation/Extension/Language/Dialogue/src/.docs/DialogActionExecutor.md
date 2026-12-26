# DialogActionExecutor

## Description

`DialogActionExecutor` is responsible for executing dialog actions with validation. It implements the Strategy pattern to execute actions in a flexible and safe way.

## Methods

### ExecuteAction(IDialogAction action, DialogContext context)
Executes a single action with validation.

**Parameters:**
- `action`: The action to execute
- `context`: The dialog context

**Returns:** true if it executed successfully, false if validation failed.

```csharp
var executor = new DialogActionExecutor();
var action = new CallbackDialogAction("test", () => Console.WriteLine("Executed"));
var context = new DialogContext("dialog1");

bool executed = executor.ExecuteAction(action, context);
```

### ExecuteActions(IEnumerable<IDialogAction> actions, DialogContext context)
Executes multiple actions sequentially.

**Parameters:**
- `actions`: Collection of actions to execute
- `context`: The dialog context

**Returns:** Number of actions executed successfully.

```csharp
var executor = new DialogActionExecutor();
var actions = new List<IDialogAction>
{
    new CallbackDialogAction("action1", () => Console.WriteLine("First")),
    new CallbackDialogAction("action2", () => Console.WriteLine("Second"))
};
var context = new DialogContext("dialog1");

int executed = executor.ExecuteActions(actions, context);
Console.WriteLine($"Executed: {executed} actions");
```

## Complete Example

```csharp
var executor = new DialogActionExecutor();
var context = new DialogContext("mainDialog");

var actions = new List<IDialogAction>
{
    new CallbackDialogAction("loadScene", () => SceneManager.Load("level1")),
    new CallbackDialogAction("playMusic", () => MusicManager.Play("ambient")),
    new CallbackDialogAction("spawnEnemies", () => EnemySpawner.Spawn(5))
};

int count = executor.ExecuteActions(actions, context);
Console.WriteLine($"{count} actions out of {actions.Count} were executed");
```

## Validation

Before executing an action, it is validated using `IDialogAction.IsValid()`. If validation fails, the action is skipped but no exception is thrown.

## Relationships

- Uses: `IDialogAction`
- Used by: `DialogManager`
