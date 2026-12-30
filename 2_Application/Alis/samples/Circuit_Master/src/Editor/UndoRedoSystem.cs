// --------------------------------------------------------------------------
//  File:UndoRedoSystem.cs
//  Alis: CIRCUIT MASTER - undo and redo snapshot stack
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The undo snapshot class
    /// </summary>
    public sealed class UndoSnapshot
    {
        /// <summary>
        /// The project
        /// </summary>
        public CircuitProject Project;
        /// <summary>
        /// The empty
        /// </summary>
        public string EditingSubcircuitId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
    }

    /// <summary>
    /// The undo redo system class
    /// </summary>
    public sealed class UndoRedoSystem
    {
        /// <summary>
        /// The undo snapshot
        /// </summary>
        private readonly List<UndoSnapshot> _undo = new List<UndoSnapshot>();
        /// <summary>
        /// The undo snapshot
        /// </summary>
        private readonly List<UndoSnapshot> _redo = new List<UndoSnapshot>();
        /// <summary>
        /// The max depth
        /// </summary>
        public int MaxDepth = 64;

        /// <summary>
        /// Gets the value of the can undo
        /// </summary>
        public bool CanUndo => _undo.Count > 0;
        /// <summary>
        /// Gets the value of the can redo
        /// </summary>
        public bool CanRedo => _redo.Count > 0;
        /// <summary>
        /// Gets the value of the undo count
        /// </summary>
        public int UndoCount => _undo.Count;
        /// <summary>
        /// Gets the value of the redo count
        /// </summary>
        public int RedoCount => _redo.Count;
        /// <summary>
        /// Gets the value of the next undo description
        /// </summary>
        public string NextUndoDescription => CanUndo ? _undo[_undo.Count - 1].Description : string.Empty;
        /// <summary>
        /// Gets the value of the next redo description
        /// </summary>
        public string NextRedoDescription => CanRedo ? _redo[_redo.Count - 1].Description : string.Empty;

        /// <summary>
        /// Clears this instance
        /// </summary>
        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }

        /// <summary>
        /// Pushes the project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="editingSubcircuitId">The editing subcircuit id</param>
        /// <param name="description">The description</param>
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

        /// <summary>
        /// Undoes the current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="currentSubcircuitId">The current subcircuit id</param>
        /// <returns>The snapshot</returns>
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

        /// <summary>
        /// Redoes the current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="currentSubcircuitId">The current subcircuit id</param>
        /// <returns>The snapshot</returns>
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
