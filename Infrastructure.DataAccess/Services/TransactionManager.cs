using System;
using System.Data;
using Infrastructure.Services.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.DataAccess.Services
{
    public class TransactionManager : ITransactionManager, IDisposable
    {
        private readonly KitosContext _context;

        public TransactionManager(KitosContext context)
        {
            _context = context;
        }

        public IDatabaseTransaction Begin()
        {
            return BeginTransaction(null);
        }

        public IDatabaseTransaction Begin(IsolationLevel isolationLevel)
        {
            return BeginTransaction(isolationLevel);
        }

        private IDatabaseTransaction BeginTransaction(IsolationLevel? isolationLevel)
        {
            var currentTransaction = _context.Database.CurrentTransaction;
            if (currentTransaction != null)
            {
                return new WithinAmbienTransaction();
            }
            var transaction = isolationLevel.HasValue
                ? _context.Database.BeginTransaction(isolationLevel.Value)
                : _context.Database.BeginTransaction();
            return new DatabaseTransaction(transaction);
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}
