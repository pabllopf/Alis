# IDialogAction

## Description

`IDialogAction` is an interface that defines the contract for executable actions in a dialog. It implements the Strategy pattern, allowing different interchangeable types of actions.

## Interface

```csharp
public interface IDialogAction
{
    string Id { get; }
    void Execute(DialogContext context);
    bool IsValid(DialogContext context);
}

public interface ICallbackDialogAction : IDialogAction
{
    void SetCallback(Action callback);
}
```

## Properties

- **Id** (string, readonly): Unique identifier of the action.

## Methods

### Execute(DialogContext context)
Executes the action with the provided context.

**Parameters:**
- `context`: The dialog context

```csharp
action.Execute(context);
```

### IsValid(DialogContext context)
Validates whether the action can run in the given context.

**Parameters:**
- `context`: The dialog context

**Returns:** true if the action is valid, false otherwise.

```csharp
if (action.IsValid(context))
{
    action.Execute(context);
}
```

## Implementations

### CallbackDialogAction
Action that executes a simple callback.

```csharp
var action = new CallbackDialogAction("sayHello", () => 
{
    Console.WriteLine("Hello!");
});
```

### Custom Implementation

```csharp
public class ChangeVariableAction : IDialogAction
{
    internal readonly string _variableKey;
    internal readonly object _value;

    public string Id { get; }

    public ChangeVariableAction(string id, string variableKey, object value)
    {
        Id = id;
        _variableKey = variableKey;
        _value = value;
    }

    public void Execute(DialogContext context)
    {
        context.SetVariable(_variableKey, _value);
    }

    public bool IsValid(DialogContext context)
    {
        return context != null && !string.IsNullOrEmpty(_variableKey);
    }
}

var action = new ChangeVariableAction("increaseHealth", "playerHealth", 100);
option.AddDialogAction(action);
```

## Strategy Pattern

This interface lets you define a family of algorithms (actions), encapsulate each one and make them interchangeable, allowing the algorithm to vary independently of the clients that use it.

## Relationships

- Used by: `DialogOption`, `DialogActionExecutor`, `DialogManager`
- Implemented by: `CallbackDialogAction` and custom actions
