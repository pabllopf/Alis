// --------------------------------------------------------------------------
//  File:UndoRedoSystem.cs
//  Alis: CIRCUIT MASTER - undo and redo snapshot stack
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    public sealed class UndoSnapshot
    {
        public CircuitProject Project;
        public string EditingSubcircuitId = string.Empty;
        public string Description = string.Empty;
    }

    public sealed class UndoRedoSystem
    {
        private readonly List<UndoSnapshot> _undo = new List<UndoSnapshot>();
        private readonly List<UndoSnapshot> _redo = new List<UndoSnapshot>();
        public int MaxDepth = 64;

        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;
        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;
        public string NextUndoDescription => CanUndo ? _undo[_undo.Count - 1].Description : string.Empty;
        public string NextRedoDescription => CanRedo ? _redo[_redo.Count - 1].Description : string.Empty;

        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }

        public void Push(CircuitProject project, string editingSubcircuitId, string description)
        {
            if (project == null) return;
            _undo.Add(new UndoSnapshot
            {
                Project = project.Clone(),
                EditingSubcircuitId = editingSubcircuitId ?? string.Empty,
                Description = description ?? "Edit"
            });
            if (_undo.Count > MaxDepth) _undo.RemoveAt(0);
            _redo.Clear();
        }

        public UndoSnapshot Undo(CircuitProject current, string currentSubcircuitId)
        {
            if (_undo.Count == 0) return null;
            UndoSnapshot snapshot = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            _redo.Add(new UndoSnapshot
            {
                Project = current.Clone(),
                EditingSubcircuitId = currentSubcircuitId ?? string.Empty,
                Description = snapshot.Description
            });
            return snapshot;
        }

        public UndoSnapshot Redo(CircuitProject current, string currentSubcircuitId)
        {
            if (_redo.Count == 0) return null;
            UndoSnapshot snapshot = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            _undo.Add(new UndoSnapshot
            {
                Project = current.Clone(),
                EditingSubcircuitId = currentSubcircuitId ?? string.Empty,
                Description = snapshot.Description
            });
            return snapshot;
        }
    }
}
