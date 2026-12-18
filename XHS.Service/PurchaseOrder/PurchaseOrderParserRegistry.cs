using System;
using System.Collections.Generic;
using System.Linq;

namespace XHS.service.PurchaseOrder
{
    public sealed class PurchaseOrderParserRegistry
    {
        private readonly IReadOnlyList<IPurchaseOrderParser> parsers;

        public PurchaseOrderParserRegistry(IEnumerable<IPurchaseOrderParser> parsers)
        {
            this.parsers = (parsers ?? Enumerable.Empty<IPurchaseOrderParser>()).ToList();
        }

        public IPurchaseOrderParser Resolve(PurchaseOrderDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            return parsers.FirstOrDefault(parser => parser.CanParse(document));
        }
    }
}
