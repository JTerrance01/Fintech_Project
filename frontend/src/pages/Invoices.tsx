import { useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';
import { Layout } from '../components/Layout';
import { useInvoices, useDeleteInvoice, useUpdateInvoiceStatus, useSendInvoice } from '../hooks/useInvoices';
import { invoicesService } from '../services/invoices';
import type { InvoiceSummary, InvoiceStatus } from '../types/invoice';

const statusColors: Record<InvoiceStatus, string> = {
  Draft: 'bg-gray-100 text-gray-800',
  Sent: 'bg-blue-100 text-blue-800',
  Paid: 'bg-green-100 text-green-800',
  Failed: 'bg-red-100 text-red-800',
  Cancelled: 'bg-gray-100 text-gray-500',
};

export function Invoices() {
  const { data, isLoading, error } = useInvoices();
  const deleteInvoice = useDeleteInvoice();
  const updateStatus = useUpdateInvoiceStatus();
  const sendInvoice = useSendInvoice();
  const [deletingId, setDeletingId] = useState<string | null>(null);
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [sendingId, setSendingId] = useState<string | null>(null);

  const handleDelete = async (invoice: InvoiceSummary) => {
    if (invoice.status !== 'Draft') {
      toast.error('Only draft invoices can be deleted');
      return;
    }

    if (!confirm(`Are you sure you want to delete ${invoice.invoiceNumber}?`)) {
      return;
    }

    setDeletingId(invoice.id);
    try {
      await deleteInvoice.mutateAsync(invoice.id);
    } finally {
      setDeletingId(null);
    }
  };

  const handleSendInvoice = async (invoice: InvoiceSummary) => {
    setSendingId(invoice.id);
    try {
      await sendInvoice.mutateAsync(invoice.id);
    } finally {
      setSendingId(null);
    }
  };

  const [downloadingId, setDownloadingId] = useState<string | null>(null);

  const handleDownloadPdf = async (invoice: InvoiceSummary) => {
    setDownloadingId(invoice.id);
    try {
      await invoicesService.downloadInvoicePdf(invoice.id);
    } catch {
      toast.error('Failed to download PDF. Please try again.');
    } finally {
      setDownloadingId(null);
    }
  };

  const handleMarkAsPaid = async (invoice: InvoiceSummary) => {
    setUpdatingId(invoice.id);
    try {
      await updateStatus.mutateAsync({ id: invoice.id, status: 'Paid' });
      toast.success('Invoice marked as paid');
    } finally {
      setUpdatingId(null);
    }
  };

  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(amount);
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    });
  };

  const isOverdue = (invoice: InvoiceSummary) => {
    if (invoice.status !== 'Sent' || !invoice.dueDate) return false;
    return new Date(invoice.dueDate) < new Date();
  };

  return (
    <Layout>
      <div className="sm:flex sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold text-gray-900">Invoices</h1>
          <p className="mt-2 text-sm text-gray-700">
            Manage your invoices and track payments.
          </p>
        </div>
        <div className="mt-4 sm:mt-0">
          <Link
            to="/invoices/new"
            className="inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500"
          >
            Create Invoice
          </Link>
        </div>
      </div>

      <div className="mt-8 bg-white shadow rounded-lg overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-gray-500">Loading invoices...</div>
        ) : error ? (
          <div className="p-8 text-center text-red-600">
            Error loading invoices: {error instanceof Error ? error.message : 'Unknown error'}
          </div>
        ) : !data?.invoices.length ? (
          <div className="p-8 text-center">
            <p className="text-gray-500">No invoices yet. Create your first invoice to get started!</p>
            <Link
              to="/invoices/new"
              className="mt-4 inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700"
            >
              Create Invoice
            </Link>
          </div>
        ) : (
          <table className="min-w-full divide-y divide-gray-200">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Invoice
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Client
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Status
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Issue Date
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Due Date
                </th>
                <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Total
                </th>
                <th className="relative px-6 py-3">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody className="bg-white divide-y divide-gray-200">
              {data.invoices.map((invoice) => (
                <tr key={invoice.id} className="hover:bg-gray-50">
                  <td className="px-6 py-4 whitespace-nowrap">
                    <Link
                      to={`/invoices/${invoice.id}`}
                      className="text-sm font-medium text-indigo-600 hover:text-indigo-900"
                    >
                      {invoice.invoiceNumber}
                    </Link>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap">
                    <div className="text-sm text-gray-900">{invoice.clientName}</div>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap">
                    <span
                      className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                        isOverdue(invoice)
                          ? 'bg-red-100 text-red-800'
                          : statusColors[invoice.status]
                      }`}
                    >
                      {isOverdue(invoice) ? 'Overdue' : invoice.status}
                    </span>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500">
                    {formatDate(invoice.issueDate)}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500">
                    {invoice.dueDate ? formatDate(invoice.dueDate) : '-'}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-900 text-right">
                    {formatCurrency(invoice.total)}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium space-x-2">
                    {invoice.status === 'Draft' && (
                      <>
                        <button
                          onClick={() => handleSendInvoice(invoice)}
                          disabled={sendingId === invoice.id}
                          className="text-blue-600 hover:text-blue-900 disabled:opacity-50"
                        >
                          {sendingId === invoice.id ? 'Sending...' : 'Send'}
                        </button>
                        <Link
                          to={`/invoices/${invoice.id}/edit`}
                          className="text-indigo-600 hover:text-indigo-900"
                        >
                          Edit
                        </Link>
                        <button
                          onClick={() => handleDelete(invoice)}
                          disabled={deletingId === invoice.id}
                          className="text-red-600 hover:text-red-900 disabled:opacity-50"
                        >
                          {deletingId === invoice.id ? 'Deleting...' : 'Delete'}
                        </button>
                      </>
                    )}
                    {invoice.status === 'Sent' && (
                      <>
                        <button
                          onClick={() => handleDownloadPdf(invoice)}
                          disabled={downloadingId === invoice.id}
                          className="text-gray-600 hover:text-gray-900 disabled:opacity-50"
                          title="Download PDF"
                        >
                          {downloadingId === invoice.id ? '...' : 'PDF'}
                        </button>
                        <button
                          onClick={() => handleMarkAsPaid(invoice)}
                          disabled={updatingId === invoice.id}
                          className="inline-flex items-center px-3 py-1.5 border border-transparent text-xs font-medium rounded-md text-white bg-green-600 hover:bg-green-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-green-500 disabled:opacity-50"
                        >
                          {updatingId === invoice.id ? 'Updating...' : 'Mark as Paid'}
                        </button>
                      </>
                    )}
                    {invoice.status === 'Paid' && (
                      <>
                        <button
                          onClick={() => handleDownloadPdf(invoice)}
                          disabled={downloadingId === invoice.id}
                          className="text-gray-600 hover:text-gray-900 disabled:opacity-50"
                          title="Download PDF"
                        >
                          {downloadingId === invoice.id ? '...' : 'PDF'}
                        </button>
                        <span className="text-green-600 text-xs">Paid</span>
                      </>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </Layout>
  );
}
