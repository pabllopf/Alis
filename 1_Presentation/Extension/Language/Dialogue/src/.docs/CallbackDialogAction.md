# CallbackDialogAction

## Description

`CallbackDialogAction` is an implementation of `IDialogAction` that executes a callback function when the action runs. It lets you define dynamic actions without creating custom classes.

## Properties

- **Id** (string, readonly): Unique identifier of the action.

## Methods

### Constructor
```csharp
public CallbackDialogAction(string id, Action callback = null)
```

```csharp
var action = new CallbackDialogAction("playSound", () => AudioManager.PlaySound("click"));
```

### Execute(DialogContext context)
Executes the callback action.

```csharp
action.Execute(context);
```

### IsValid(DialogContext context)
Validates whether the action can run (always true if the context is not null).

```csharp
if (action.IsValid(context))
{
    action.Execute(context);
}
```

### SetCallback(Action callback)
Sets or changes the callback.

```csharp
action.SetCallback(() => Console.WriteLine("New action"));
```

## Complete Example

```csharp
var soundAction = new CallbackDialogAction("playSound");
soundAction.SetCallback(() => 
{
    Console.WriteLine("🔊 Sound played");
});

var option = new DialogOption("Accept", () => Console.WriteLine("Accepted"));
option.AddDialogAction(soundAction);

```

## Use Case

Ideal for:
- Playing sounds or music
- Showing animations
- Changing game variables
- Teleporting the player
- Updating UI

## Relationships

- Implements: `IDialogAction`, `ICallbackDialogAction`
- Used by: `DialogOption`, `DialogActionExecutor`
