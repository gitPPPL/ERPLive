
var globalVars = window.globalVariables || {};
let LoginDate = globalVars.LoginDate;
var controllerName = window.location.pathname.split('/')[1];

$(document).ready(async function () {

    // Set Default Dates
    SetFYDate('DtFromDate', LoginDate);
    SetFYDate('DtToDate', LoginDate);

    $('#ddlDocType').on('change', function () {
        $('input[name="EYDate"]').prop('checked', false);
    });

    $('#btn_Search').on('click', async function ()
    {       
            await FetchData(); 
    });

    async function FetchData() {

        try {

            const fromDate = $('#DtFromDate').val();
            const toDate = $('#DtToDate').val();
            const searchText = $('#TXT_SEARCH').val().trim();
            const vType = $('#ddlDocType').val();

            // EY Date Radio Button
            const selectedEYDate = $('input[name="EYDate"]:checked').val();

            const cbEYSale = selectedEYDate === 'Outgoing' ? '1' : '0';
            const cbEYPurchase = selectedEYDate === 'Incoming' ? '1' : '0';

            // Validation
            if (!fromDate) {
                toastr.warning('Please select From Date');
                return;
            }

            if (!toDate) {
                toastr.warning('Please select To Date');
                return;
            }

            if (new Date(fromDate) > new Date(toDate)) {
                toastr.warning('From Date cannot be greater than To Date');
                return;
            }

            // Request Data
            const requestData = {
                vType: vType || null,
                fromDate: fromDate,
                toDate: toDate,
                cbEYSale: cbEYSale,
                cbEYPurchase: cbEYPurchase
            };

            $('#btn_Search').prop('disabled', true);

            const response = await $.ajax({
                url: `/${controllerName}/GetData`,
                type: 'POST',
                data: requestData
            });

            const table = $('#tblTransportRateQuotation');
            const thead = table.find('thead');
            const tbody = table.find('tbody');

            thead.empty();
            tbody.empty();

            if (response.success !== true) {
                toastr.error(response.message || 'Unable to fetch data');
                return;
            }

            console.log('Response Data:', response);

            const data = Array.isArray(response.data) ? response.data : [];

            if (data.length === 0) {
                toastr.info('No records found');
                return;
            }

            // Get Dynamic Headers From First Row
            const headers = Object.keys(data[0]);

            // HTML Escape Function
            function escapeHtml(value) {

                return String(value)
                    .replace(/&/g, '&amp;')
                    .replace(/</g, '&lt;')
                    .replace(/>/g, '&gt;')
                    .replace(/"/g, '&quot;')
                    .replace(/'/g, '&#039;');
            }

            // Generate Table Header
            let headerHtml = '<tr>';

            headers.forEach(header => {
                headerHtml += `<th>${escapeHtml(header)}</th>`;
            });

            headerHtml += '</tr>';

            thead.html(headerHtml);

            // Generate Table Rows
            let rows = '';

            data.forEach(item => {

                rows += '<tr>';

                headers.forEach(field => {

                    let value = item[field];

                    if (value === null || value === undefined) {
                        value = '';
                    }

                    rows += `<td>${escapeHtml(value)}</td>`;

                });

                rows += '</tr>';

            });

            tbody.html(rows);

        }
        catch (error) {

            console.error('FetchData Error:', error);

            $('#tblTransportRateQuotation thead').empty();
            $('#tblTransportRateQuotation tbody').empty();

            toastr.error(
                error.responseJSON?.message ||
                'Something went wrong while fetching data'
            );

        }
        finally {

            $('#btn_Search').prop('disabled', false);

        }

    }
    function escapeHtml(value) {
        return String(value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#039;');
    }

});
