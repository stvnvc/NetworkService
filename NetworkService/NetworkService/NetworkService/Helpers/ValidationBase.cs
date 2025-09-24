using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using NetworkService.Helpers;

namespace NetworkService.Helpers
{
    public abstract class ValidationBase : BindableBase, INotifyDataErrorInfo
    {
        private readonly Dictionary<string, List<string>> _errors = new Dictionary<string, List<string>>();

        public event EventHandler<DataErrorsChangedEventArgs> ErrorsChanged;

        public bool HasErrors => _errors.Count > 0;

        public IEnumerable GetErrors(string propertyName)
        {
            if (string.IsNullOrEmpty(propertyName))
            {
                return null;
            }

            List<string> list;
            return _errors.TryGetValue(propertyName, out list) ? list : null;
        }

        protected void SetErrors(string propertyName, IEnumerable<string> errors)
        {
            if (string.IsNullOrEmpty(propertyName))
                return;

            if (errors == null)
            {
                if (_errors.Remove(propertyName))
                {
                    OnErrorsChanged(propertyName);
                }
                return;
            }

            var list = new List<string>(errors);
            if (list.Count == 0)
            {
                if (_errors.Remove(propertyName))
                {
                    OnErrorsChanged(propertyName);
                }
            }
            else
            {
                _errors[propertyName] = list;
                OnErrorsChanged(propertyName);
            }
        }

        protected void ClearErrors(string propertyName)
        {
            if (string.IsNullOrEmpty(propertyName))
                return;

            if (_errors.Remove(propertyName))
            {
                OnErrorsChanged(propertyName);
            }
        }

        protected void AddError(string propertyName, string error)
        {
            if (string.IsNullOrEmpty(propertyName) || string.IsNullOrEmpty(error))
                return;

            List<string> list;
            if (!_errors.TryGetValue(propertyName, out list))
            {
                list = new List<string>();
                _errors[propertyName] = list;
            }

            if (!list.Contains(error))
            {
                list.Add(error);
                OnErrorsChanged(propertyName);
            }
        }

        protected void OnErrorsChanged(string propertyName)
        {
            var handler = ErrorsChanged;
            if (handler != null)
            {
                handler(this, new DataErrorsChangedEventArgs(propertyName));
            }
        }
    }
}
