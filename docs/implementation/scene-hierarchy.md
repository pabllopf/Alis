# Scene GameObject hierarchy

Scene objects support Unity-style parent/child relationships for logical grouping and inherited
transforms.

## Model and transforms

- `SceneObject.ParentId` stores the parent object identifier (`0` for scene roots) and is
  serialized by `SceneDocumentCodec`.
- `Position`, `Rotation` and `Scale` are local values relative to the parent transform; root
  objects keep the previous world-space semantics because they have no parent.
- `SceneHierarchy` resolves the composed world transform and inherited `Active`/`Visible`
  state. World position, rotation and scale are composed through the full ancestor chain:
  child local position is scaled and rotated by the parent, rotations add, and scales multiply.
- `SceneHierarchy.SetParent` preserves world position, rotation and scale by default while
  recomputing the local transform relative to the new parent. Self-parenting, missing parents
  and cycles are rejected; deserialization normalizes corrupt parent links.
- Rendering, hit testing, selection bounds, gizmos, physics, ECS sync, gameplay, camera follow,
  spatial audio, animation/scripts and runtime metrics use the resolved hierarchy transforms
  and inherited active/visible state.
- Deleting a parent deletes its descendants and removes joints that reference any removed
  object. Duplicating or copy/pasting a parent includes its descendant subtree with remapped
  parent links.

## Hierarchy window and context menu

- The Hierarchy window renders the active scene as a Unity-style scene root row: a foldout
  arrow, an isometric scene cube glyph and the scene name (`SampleScene`, etc.), with the scene
  objects nested underneath as a tree with vertical ancestor guide lines and elbow connectors
  for every parent/child level. The list has a muted `Name` header; collapsing the scene root
  hides all object rows and clicking it again expands them; clicking the scene row also clears
  the object selection, selects the scene and brings the Inspector forward to show the scene
  properties (name, world size, background, gravity, audio listener, gameplay camera and scene
  details). Search forces the scene root
  expanded to show matches, and revealing a hierarchy object clears a collapsed scene root. In
  the default editor layout the Hierarchy is docked on the left; the Inspector is docked on the
  right. Search keeps matching objects, their ancestor path and descendants of matching parents.
- Object rows no longer show per-object eye (visibility) and lock buttons; visibility and lock
  state remain editable from the Inspector object header. Each row renders the object's selected
  icon/color (or shape icon for Auto) to the left of its name using the color configured in the
  Inspector icon picker. Left-clicking selects/toggles selection, double-clicking frames the
  object, and the full GameObject context menu opens strictly on right-click.
- Dragging one hierarchy object onto another parents the dragged object under the drop target
  while preserving its world transform.
- The GameObject context menu adds **Set Parent** (including **None** to unparent) and
  **Create Empty Child** now creates a real child of the targeted object.
- Inactive-in-hierarchy rows are dimmed; toggling a parent's active state disables its
  descendants without changing their individual active flags.

## Verification

`SceneHierarchyTests` covers transform composition, inherited active/visible state, reparenting
with world-transform preservation, cycle rejection, codec round-trip and corrupt-link
normalization, editor create/duplicate/delete/undo behavior, scene-root/nested hierarchy
rendering, scene tree guide rendering, collapsed scene reveal, empty-scene rendering, and
right-click-only object context menu activation.
