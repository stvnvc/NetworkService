using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace NetworkService.Services
{
    public class UndoService
    {
        private static readonly Lazy<UndoService> _lazy = new Lazy<UndoService>(() => new UndoService());
        public static UndoService Instance => _lazy.Value;

        private readonly Stack<Action> _undoStack = new Stack<Action>();

        private UndoService() { }

        public bool CanUndo => _undoStack.Count > 0;

        public void RegisterUndo(Action inverseAction)
        {
            if (inverseAction == null) return;
            _undoStack.Push(inverseAction);
            CommandManager.InvalidateRequerySuggested();
        }

        public void Undo()
        {
            if (!CanUndo) return;
            var action = _undoStack.Pop();
            // UI nit
            if (Application.Current != null && !Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.Invoke(action);
            }
            else
            {
                action();
            }
            CommandManager.InvalidateRequerySuggested();
        }

        public void Clear()
        {
            _undoStack.Clear();
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
