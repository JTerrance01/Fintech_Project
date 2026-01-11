import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { publicService } from '../services/public';
import type { PublicInvoice } from '../types/publicInvoice';

const statusColors: Record<string, string> = {
  Draft: 'bg-gray-100 text-gray-800',
  Sent: 'bg-blue-100 text-blue-800',
  Paid: 'bg-green-100 text-green-800',
  Failed: 'bg-red-100 text-red-800',
  Cancelled: 'bg-gray-100 text-gray-500',
};

export function PublicInvoice() {
  const { publicGuid } = useParams<{ publicGuid: string }>();
  const [invoice, setInvoice] = useState<PublicInvoice | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!publicGuid) return;

    publicService
      .getInvoice(publicGuid)
      .then(setInvoice)
      .catch((err) => setError(err.message))
      .finally(() => setIsLoading(false));
  }, [publicGuid]);

  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(amount);
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'long',
      day: 'numeric',
    });
  };

  const handleDownloadPdf = () => {
    if (!publicGuid) return;
    window.open(publicService.getInvoicePdfUrl(publicGuid), '_blank');
  };

  if (isLoading) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <div className="text-gray-500">Loading invoice...</div>
      </div>
    );
  }

  if (error || !invoice) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-gray-900 mb-2">Invoice Not Found</h1>
          <p className="text-gray-500">
            This invoice link may be invalid or expired.
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50 py-8">
      <div className="max-w-3xl mx-auto px-4">
        {/* Header */}
        <div className="bg-white shadow rounded-lg overflow-hidden">
          <div className="bg-indigo-600 px-6 py-8">
            <div className="flex justify-between items-start">
              <div>
                <h1 className="text-2xl font-bold text-white">
                  {invoice.freelancerName}
                </h1>
                <p className="text-indigo-200 mt-1">Invoice</p>
              </div>
              <div className="text-right">
                <p className="text-white font-semibold text-lg">
                  {invoice.invoiceNumber}
                </p>
                <span
                  className={`inline-flex items-center px-3 py-1 rounded-full text-sm font-medium mt-2 ${
                    statusColors[invoice.status] || 'bg-gray-100 text-gray-800'
                  }`}
                >
                  {invoice.status}
                </span>
              </div>
            </div>
          </div>

          <div className="px-6 py-6">
            {/* Bill To / Dates */}
            <div className="grid grid-cols-2 gap-6 mb-8">
              <div>
                <h3 className="text-sm font-medium text-gray-500 uppercase tracking-wide mb-2">
                  Bill To
                </h3>
                <p className="text-gray-900 font-semibold">{invoice.client.name}</p>
                {invoice.client.company && (
                  <p className="text-gray-600">{invoice.client.company}</p>
                )}
                <p className="text-gray-600">{invoice.client.email}</p>
              </div>
              <div className="text-right">
                <div className="mb-2">
                  <span className="text-sm text-gray-500">Issue Date: </span>
                  <span className="text-gray-900">{formatDate(invoice.issueDate)}</span>
                </div>
                {invoice.dueDate && (
                  <div>
                    <span className="text-sm text-gray-500">Due Date: </span>
                    <span className="text-gray-900">{formatDate(invoice.dueDate)}</span>
                  </div>
                )}
              </div>
            </div>

            {/* Line Items */}
            <table className="w-full mb-8">
              <thead>
                <tr className="border-b border-gray-200">
                  <th className="py-3 text-left text-sm font-medium text-gray-500 uppercase tracking-wide">
                    Description
                  </th>
                  <th className="py-3 text-center text-sm font-medium text-gray-500 uppercase tracking-wide">
                    Qty
                  </th>
                  <th className="py-3 text-right text-sm font-medium text-gray-500 uppercase tracking-wide">
                    Rate
                  </th>
                  <th className="py-3 text-right text-sm font-medium text-gray-500 uppercase tracking-wide">
                    Amount
                  </th>
                </tr>
              </thead>
              <tbody>
                {invoice.lineItems.map((item, index) => (
                  <tr key={index} className="border-b border-gray-100">
                    <td className="py-4 text-gray-900">{item.description}</td>
                    <td className="py-4 text-center text-gray-600">
                      {item.quantity.toFixed(2)}
                    </td>
                    <td className="py-4 text-right text-gray-600">
                      {formatCurrency(item.rate)}
                    </td>
                    <td className="py-4 text-right text-gray-900 font-medium">
                      {formatCurrency(item.total)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>

            {/* Totals */}
            <div className="flex justify-end">
              <div className="w-64">
                <div className="flex justify-between py-2">
                  <span className="text-gray-600">Subtotal</span>
                  <span className="text-gray-900">{formatCurrency(invoice.subtotal)}</span>
                </div>
                {invoice.taxRate > 0 && (
                  <div className="flex justify-between py-2">
                    <span className="text-gray-600">
                      Tax ({(invoice.taxRate * 100).toFixed(2)}%)
                    </span>
                    <span className="text-gray-900">
                      {formatCurrency(invoice.taxAmount)}
                    </span>
                  </div>
                )}
                <div className="flex justify-between py-3 border-t border-gray-200 mt-2">
                  <span className="text-lg font-semibold text-gray-900">Total</span>
                  <span className="text-lg font-semibold text-gray-900">
                    {formatCurrency(invoice.total)}
                  </span>
                </div>
              </div>
            </div>

            {/* Notes */}
            {invoice.notes && (
              <div className="mt-8 p-4 bg-gray-50 rounded-lg">
                <h3 className="text-sm font-medium text-gray-500 uppercase tracking-wide mb-2">
                  Notes
                </h3>
                <p className="text-gray-700 whitespace-pre-wrap">{invoice.notes}</p>
              </div>
            )}

            {/* Actions */}
            <div className="mt-8 flex justify-center space-x-4">
              <button
                onClick={handleDownloadPdf}
                className="inline-flex items-center px-6 py-3 border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500"
              >
                <svg
                  className="w-5 h-5 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M12 10v6m0 0l-3-3m3 3l3-3m2 8H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"
                  />
                </svg>
                Download PDF
              </button>
              {invoice.status === 'Sent' && (
                <button
                  disabled
                  className="inline-flex items-center px-6 py-3 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-green-600 hover:bg-green-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-green-500 disabled:opacity-50"
                >
                  <svg
                    className="w-5 h-5 mr-2"
                    fill="none"
                    viewBox="0 0 24 24"
                    stroke="currentColor"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                      d="M3 10h18M7 15h1m4 0h1m-7 4h12a3 3 0 003-3V8a3 3 0 00-3-3H6a3 3 0 00-3 3v8a3 3 0 003 3z"
                    />
                  </svg>
                  Pay Now (Coming Soon)
                </button>
              )}
              {invoice.status === 'Paid' && (
                <span className="inline-flex items-center px-6 py-3 text-green-600 font-medium">
                  <svg
                    className="w-5 h-5 mr-2"
                    fill="none"
                    viewBox="0 0 24 24"
                    stroke="currentColor"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                      d="M5 13l4 4L19 7"
                    />
                  </svg>
                  Paid
                </span>
              )}
            </div>
          </div>
        </div>

        {/* Footer */}
        <p className="text-center text-gray-500 text-sm mt-8">
          Powered by Freelancer Freedom
        </p>
      </div>
    </div>
  );
}
