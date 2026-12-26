# Dialog

## Description

The `Dialog` class represents a conversation node in a dialog tree. It contains the text to display, the available options and references to related dialogs (branches and parent).

## Properties

- **Id** (string): Unique identifier of the dialog.
- **Text** (string): Dialog text to display.
- **Options** (List<DialogOption>): List of options available in this dialog.
- **Branches** (Dictionary<string, Dialog>): Derived dialogs (tree branches).
- **ParentDialogId** (string): ID of the parent dialog for backward navigation.

## Methods

### AddOption(DialogOption option)
Adds an option to the dialog.

```csharp
var dialog = new Dialog("greeting", "Hello, how are you?");
var option = new DialogOption("Good", () => Console.WriteLine("Excellent!"));
dialog.AddOption(option);
```

### AddBranch(string key, Dialog dialog)
Adds a derived dialog with an identifying key.

```csharp
var mainDialog = new Dialog("main", "Main menu");
var optionDialog = new Dialog("option1", "You selected option 1");
mainDialog.AddBranch("path1", optionDialog);
```

### GetBranch(string key)
Gets a derived dialog by key.

```csharp
var branch = dialog.GetBranch("path1");
```

## Use Case

Ideal for creating decision trees in games, interactive applications or option-based dialog systems.

## Relationships

- Contains: `DialogOption`
- Referenced by: `DialogManager`
