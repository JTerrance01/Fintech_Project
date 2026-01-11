import { Link } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { useDashboard } from '../hooks/useDashboard';

const statusColors: Record<string, string> = {
  Draft: 'bg-gray-100 text-gray-800',
  Sent: 'bg-blue-100 text-blue-800',
  Paid: 'bg-green-100 text-green-800',
  Overdue: 'bg-red-100 text-red-800',
  Failed: 'bg-red-100 text-red-800',
  Cancelled: 'bg-gray-100 text-gray-500',
};

export function Dashboard() {
  const { data, isLoading } = useDashboard();

  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(amount);
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric',
    });
  };

  return (
    <Layout>
      {/* KPI Cards */}
      <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="p-5">
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div className="rounded-md bg-green-500 p-3">
                  <svg className="h-6 w-6 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                  </svg>
                </div>
              </div>
              <div className="ml-5 w-0 flex-1">
                <dl>
                  <dt className="text-sm font-medium text-gray-500 truncate">Total Paid</dt>
                  <dd className="text-lg font-semibold text-gray-900">
                    {isLoading ? '...' : formatCurrency(data?.metrics.totalPaid ?? 0)}
                  </dd>
                </dl>
              </div>
            </div>
          </div>
        </div>

        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="p-5">
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div className="rounded-md bg-yellow-500 p-3">
                  <svg className="h-6 w-6 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
                  </svg>
                </div>
              </div>
              <div className="ml-5 w-0 flex-1">
                <dl>
                  <dt className="text-sm font-medium text-gray-500 truncate">Outstanding</dt>
                  <dd className="text-lg font-semibold text-gray-900">
                    {isLoading ? '...' : formatCurrency(data?.metrics.outstanding ?? 0)}
                  </dd>
                </dl>
              </div>
            </div>
          </div>
        </div>

        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="p-5">
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div className="rounded-md bg-red-500 p-3">
                  <svg className="h-6 w-6 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
                  </svg>
                </div>
              </div>
              <div className="ml-5 w-0 flex-1">
                <dl>
                  <dt className="text-sm font-medium text-gray-500 truncate">Overdue</dt>
                  <dd className="text-lg font-semibold text-gray-900">
                    {isLoading ? '...' : formatCurrency(data?.metrics.overdue ?? 0)}
                  </dd>
                </dl>
              </div>
            </div>
          </div>
        </div>

        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="p-5">
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div className="rounded-md bg-indigo-500 p-3">
                  <svg className="h-6 w-6 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
                  </svg>
                </div>
              </div>
              <div className="ml-5 w-0 flex-1">
                <dl>
                  <dt className="text-sm font-medium text-gray-500 truncate">MRR</dt>
                  <dd className="text-lg font-semibold text-gray-900">
                    {isLoading ? '...' : formatCurrency(data?.metrics.mrr ?? 0)}
                  </dd>
                </dl>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Revenue Stats */}
      <div className="mt-6 grid grid-cols-1 gap-5 sm:grid-cols-2">
        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="p-5">
            <div className="flex items-center justify-between">
              <div>
                <dt className="text-sm font-medium text-gray-500 truncate">Net Revenue</dt>
                <dd className="mt-1 text-2xl font-semibold text-green-600">
                  {isLoading ? '...' : formatCurrency(data?.metrics.netRevenue ?? 0)}
                </dd>
                <p className="mt-1 text-xs text-gray-500">After payment processing fees</p>
              </div>
              <div className="text-right">
                <dt className="text-sm font-medium text-gray-500 truncate">Total Fees</dt>
                <dd className="mt-1 text-lg font-medium text-red-500">
                  -{isLoading ? '...' : formatCurrency(data?.metrics.totalFees ?? 0)}
                </dd>
              </div>
            </div>
          </div>
        </div>
        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="p-5">
            <div className="flex items-center justify-between">
              <div>
                <dt className="text-sm font-medium text-gray-500 truncate">Total Clients</dt>
                <dd className="mt-1 text-2xl font-semibold text-gray-900">
                  {isLoading ? '...' : data?.metrics.totalClients ?? 0}
                </dd>
              </div>
              <div className="text-right">
                <dt className="text-sm font-medium text-gray-500 truncate">Total Invoices</dt>
                <dd className="mt-1 text-2xl font-semibold text-gray-900">
                  {isLoading ? '...' : data?.metrics.totalInvoices ?? 0}
                </dd>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Invoice Stats */}
      <div className="mt-4 grid grid-cols-3 gap-5">
        <div className="bg-white px-4 py-5 shadow rounded-lg overflow-hidden sm:p-6">
          <dt className="text-sm font-medium text-gray-500 truncate">Draft</dt>
          <dd className="mt-1 text-3xl font-semibold text-gray-900">
            {isLoading ? '...' : data?.metrics.draftInvoices ?? 0}
          </dd>
        </div>
        <div className="bg-white px-4 py-5 shadow rounded-lg overflow-hidden sm:p-6">
          <dt className="text-sm font-medium text-gray-500 truncate">Sent</dt>
          <dd className="mt-1 text-3xl font-semibold text-blue-600">
            {isLoading ? '...' : data?.metrics.sentInvoices ?? 0}
          </dd>
        </div>
        <div className="bg-white px-4 py-5 shadow rounded-lg overflow-hidden sm:p-6">
          <dt className="text-sm font-medium text-gray-500 truncate">Overdue</dt>
          <dd className="mt-1 text-3xl font-semibold text-red-600">
            {isLoading ? '...' : data?.metrics.overdueInvoices ?? 0}
          </dd>
        </div>
      </div>

      {/* Recent Invoices */}
      <div className="mt-8">
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <div className="flex justify-between items-center mb-4">
              <h3 className="text-lg leading-6 font-medium text-gray-900">Recent Invoices</h3>
              <Link
                to="/invoices"
                className="text-sm text-indigo-600 hover:text-indigo-900"
              >
                View all
              </Link>
            </div>
            {isLoading ? (
              <div className="text-center py-8 text-gray-500">Loading...</div>
            ) : !data?.recentInvoices.length ? (
              <div className="text-center py-12 text-gray-500">
                <p>No invoices yet. Create your first invoice to get started!</p>
                <Link
                  to="/invoices/new"
                  className="mt-4 inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700"
                >
                  Create Invoice
                </Link>
              </div>
            ) : (
              <div className="overflow-hidden">
                <table className="min-w-full divide-y divide-gray-200">
                  <thead>
                    <tr>
                      <th className="py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Invoice
                      </th>
                      <th className="py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Client
                      </th>
                      <th className="py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Status
                      </th>
                      <th className="py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Amount
                      </th>
                      <th className="py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Date
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-gray-200">
                    {data.recentInvoices.map((invoice) => (
                      <tr key={invoice.id}>
                        <td className="py-4 whitespace-nowrap">
                          <Link
                            to={`/invoices/${invoice.id}`}
                            className="text-sm font-medium text-indigo-600 hover:text-indigo-900"
                          >
                            {invoice.invoiceNumber}
                          </Link>
                        </td>
                        <td className="py-4 whitespace-nowrap text-sm text-gray-900">
                          {invoice.clientName}
                        </td>
                        <td className="py-4 whitespace-nowrap">
                          <span
                            className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                              statusColors[invoice.status] || 'bg-gray-100 text-gray-800'
                            }`}
                          >
                            {invoice.status}
                          </span>
                        </td>
                        <td className="py-4 whitespace-nowrap text-sm text-gray-900 text-right">
                          {formatCurrency(invoice.total)}
                        </td>
                        <td className="py-4 whitespace-nowrap text-sm text-gray-500 text-right">
                          {formatDate(invoice.issueDate)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      </div>
    </Layout>
  );
}
