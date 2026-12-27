# Node Graph Editor Interaction

The visual scripting **Node Graph** window renders each scene object's `SceneNodeGraph` with
ImNodes and lets nodes be placed on the canvas before wiring execution pins.

## Node placement and movement

- Node dragging is handled directly by `NodeGraphWindow` instead of relying on the ImNodes
  built-in drag update. This avoids the per-frame jump/snap caused by scaling an already
  rendered ImNodes delta after `EndNodeEditor`.
- Pointer movement is sampled from ImGui's frame `MouseDelta` and multiplied by the configured
  node move speed before the node is positioned, so the node moves smoothly while the mouse is
  held and stays exactly where it is released when the mouse stops.
- The default node move speed is **0.35x**. The toolbar **Node move speed** slider accepts
  values from **0.05x to 1.00x** in **0.005x** steps; holding **Shift** while dragging applies
  an additional 0.35x fine-placement multiplier.
- Clicking a node selects it immediately (even though the ImNodes built-in draggable flag is
  disabled for manual placement). Pin/attribute interactions are detected before starting a
  node drag, so wiring links from output to input pins is not mistaken for a node drag.
- While a node drag is active the canvas panning offset is captured and restored before and
  after `EndNodeEditor`. ImNodes auto-pans when a node interaction pointer leaves the canvas;
  anchoring the panning offset prevents that from moving the grid background while a node is
  being dragged, even at the edges of a small docked window.
- Dragging records a single undo snapshot on the first movement frame; **Undo** restores the
  node to its pre-drag position. Arrange still resets all nodes to the tidy grid.
- Play mode keeps nodes read-only and non-draggable.

## Tests

`test/NodeGraphWindowTest.cs` verifies rendering, node selection and dragging at the default
speed, that a stationary frame after a drag does not snap or drift, that undo restores the
initial position and that dragging a node past the canvas edge keeps the canvas panning
anchored. The drag expectation is 10 px of mouse movement producing 3.5 px of node movement at
the 0.35x default speed.
