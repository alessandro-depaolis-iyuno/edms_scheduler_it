using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Infrastructure
{
    /// <summary>
    /// Defines a scope wherein only one ObjectContext instance is created, and shared by all
    /// of those who use it. Instances of this class are supposed to be used in a using() 
    /// statement.
    /// </summary>
    /// <typeparam name="T">An ObjectContext type.</typeparam>
    public class UnitOfWorkScope<T> : IDisposable where T : IUnitOfWork
    {
        [ThreadStatic]
        private static UnitOfWorkScope<T> _currentScope;
        private T _unitOfWork;
        private bool _isDisposed, _saveAllChangesAtEndOfScope;

        /// <summary>
        /// Gets or sets a boolean value that indicates whether to automatically save 
        /// all object changes at end of the scope.
        /// </summary>
        public bool SaveAllChangesAtEndOfScope
        {
            get { return _saveAllChangesAtEndOfScope; }
            set { _saveAllChangesAtEndOfScope = value; }
        }

        /// <summary>
        /// Returns a reference to the ObjectContext that is created for the current scope. If
        /// no scope currently exists, null is returned.
        /// </summary>
        public static T CurrentUnitOfWork
        {
            get { return _currentScope != null ? _currentScope._unitOfWork : default(T); }
        }

        /// <summary>
        /// Default constructor. Object changes are not automatically saved at the end of the scope.
        /// </summary>
        public UnitOfWorkScope()
            : this(false)
        { }

        /// <summary>
        /// Parameterized constructor.
        /// </summary>
        /// <param name="saveAllChangesAtEndOfScope">
        /// A boolean value that indicates whether to automatically save 
        /// all object changes at end of the scope.
        /// </param>
        public UnitOfWorkScope(bool saveAllChangesAtEndOfScope)
        {
            if (_currentScope != null && !_currentScope._isDisposed)
                throw new InvalidOperationException("ObjectContextScope instances cannot be nested.");

            _saveAllChangesAtEndOfScope = saveAllChangesAtEndOfScope;
            _unitOfWork = IoC.Resolve<T>();
            _isDisposed = false;
            Thread.BeginThreadAffinity();
            System.Diagnostics.Debug.WriteLine("Begin of ObjectContextScope");
            _currentScope = this;
        }

        /// <summary>
        /// Disposes the ObjectContext.
        /// </summary>
        public void Dispose()
        {
            if (!_isDisposed)
            {
                _currentScope = null;
                Thread.EndThreadAffinity();
                if (_saveAllChangesAtEndOfScope)
                    _unitOfWork.Commit();
                _unitOfWork.Dispose();
                _isDisposed = true;

                System.Diagnostics.Debug.WriteLine("End of ObjectContextScope");
            }
        }
    }
}
