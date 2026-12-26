# DialogEventPublisher

## Description

`DialogEventPublisher` implements the Observer pattern to publish dialog events to multiple subscribed observers. It lets external components react to dialog events without direct coupling.

## Methods

### Subscribe(IDialogEventObserver observer)
Subscribes an observer to dialog events.

**Parameters:**
- `observer`: Observer to subscribe

```csharp
var publisher = new DialogEventPublisher();
var observer = new MyDialogObserver();
publisher.Subscribe(observer);
```

### Unsubscribe(IDialogEventObserver observer)
Unsubscribes an observer.

**Parameters:**
- `observer`: Observer to unsubscribe

```csharp
publisher.Unsubscribe(observer);
```

### Publish(DialogEvent dialogEvent)
Publishes an event to all subscribed observers.

**Parameters:**
- `dialogEvent`: Event to publish

```csharp
var dialogEvent = new DialogEvent(DialogEventType.OnDialogStart, "intro");
publisher.Publish(dialogEvent);
```

### GetObserverCount()
Gets the number of subscribed observers.

**Returns:** Number of observers.

```csharp
int count = publisher.GetObserverCount();
Console.WriteLine($"Observers: {count}");
```

### ClearObservers()
Removes all subscribed observers.

```csharp
publisher.ClearObservers();
```

## Complete Example

```csharp
class MyDialogObserver : IDialogEventObserver
{
    public void OnDialogEvent(DialogEvent dialogEvent)
    {
        switch (dialogEvent.EventType)
        {
            case DialogEventType.OnDialogStart:
                Console.WriteLine($"Dialog started: {dialogEvent.DialogId}");
                break;
            case DialogEventType.OnDialogEnd:
                Console.WriteLine($"Dialog ended: {dialogEvent.DialogId}");
                break;
            case DialogEventType.OnOptionSelected:
                Console.WriteLine("Option selected");
                break;
        }
    }
}

var publisher = new DialogEventPublisher();
var observer1 = new MyDialogObserver();
var observer2 = new MyDialogObserver();

publisher.Subscribe(observer1);
publisher.Subscribe(observer2);

var @event = new DialogEvent(DialogEventType.OnDialogStart, "intro");
publisher.Publish(@event); // Both observers receive the notification

Console.WriteLine($"Active observers: {publisher.GetObserverCount()}"); // 2

publisher.Unsubscribe(observer1);
publisher.Publish(@event); // Only observer2 receives the notification
```

## Patterns

Implements the **Observer** pattern for decoupling:
- Observers do not need to know the publisher
- The publisher does not need to know the details of the observers
- Multiple observers can react to the same event

## Relationships

- Publishes: `DialogEvent`
- Notifies: `IDialogEventObserver`
- Used by: `DialogManager`
