
var globalVars = window.globalVariables || {};

let LoginDate = globalVars.LoginDate;
var controllerName = window.location.pathname.split('/')[1];

let TabcolNameList = [];
let colNameList = [];

// Store checkbox selections between category changes
let CheckedTableCodes = new Set();

$(document).ready(async function () {

    // SET DEFAULT DATES
    SetFYDate('DtFromDate', LoginDate);
    SetFYDate('DtToDate', LoginDate);

    // FETCH TABLE DATA
    await FetchTabcolName();

    $(document).on('change', 'input[name="EYDate"]', function () {

        let selectedType = $(this).val();

        if (selectedType === "Master") {

            LoadAvailableTables("MASTER");

        }
        else if (selectedType === "Sale") {

            LoadAvailableTables("SALE");

        }
        else if (selectedType === "Purchase") {

            LoadAvailableTables("PURCHASE");

        }
        else if (selectedType === "blank") {

            $('#tblSelectTable tbody').empty();

        }

    });

    $(document).on('change', '.chkSelectTable', function () {

        let code = String($(this).data('code'));

        if ($(this).is(':checked')) {

            CheckedTableCodes.add(code);

        }
        else {

            CheckedTableCodes.delete(code);

        }

    });

    $(document).on('click', '#btnTableAdd', function () {

        let selectedTables = $('#tblSelectTable tbody .chkSelectTable:checked');

        if (selectedTables.length === 0) {

            toastr.warning("Please select at least one table.");
            return;

        }

        selectedTables.each(function () {

            let code = $(this).data('code');
            let tableName = $(this).data('table');
            let aliasName = $(this).data('alias');
            let type = $(this).data('type');

            // CHECK DUPLICATE TABLE
            let alreadyExists = $('#tblSelectedTable tbody tr').filter(function ()
            {
                return String($(this).attr('data-code')) === String(code);

            }).length > 0;

            if (alreadyExists)
            {
                return;
            }

            let html = `
            <tr data-code="${code}"
                data-table="${tableName}"
                data-type="${type}">

                <td>
                    <div class="fw-semibold">${escapeHtml(aliasName)}</div>
                    <small class="text-muted">${escapeHtml(tableName)}</small>
                </td>

            </tr>`;

            $('#tblSelectedTable tbody').append(html);

        });

        // IMPORTANT:
        // Do not uncheck available table checkboxes.

    });

    $(document).on('change', 'input[name="EYDate"]', function () {

        let selectedType = $(this).val();

        // CLEAR ALL THREE TABLES
        $('#tblSelectTable tbody').empty();
        $('#tblSelectedTable tbody').empty();
        $('#tblSelectColumns tbody').empty();

        // CLEAR CHECKBOX SELECTION
        CheckedTableCodes.clear();

        // LOAD TABLES BASED ON CATEGORY
        if (selectedType === "Master")
        {
            LoadAvailableTables("MASTER");
        }
        else if (selectedType === "Sale")
        {
            LoadAvailableTables("SALE");
        }
        else if (selectedType === "Purchase")
        {
            LoadAvailableTables("PURCHASE");
        }
        else if (selectedType === "blank")
        {
        }

    });

});

async function FetchTabcolName() {

    try {

        const Res = await $.ajax({
            url: '/SalesCustomReport/GetData',
            type: 'POST',
            dataType: 'json'
        });

        if (Res.success) {

            TabcolNameList = Res.data || [];

            console.log("TabcolNameList:", TabcolNameList);

            let selectedType = $('input[name="EYDate"]:checked').val();

            if (selectedType) {
                LoadAvailableTables(selectedType);
            }

        }
        else {

            console.log("Error:", Res.message);
            TabcolNameList = [];

        }

    }
    catch (error) {

        console.log("Error fetching table data:", error);

    }

}



async function FetchcolName() {

    try {

        const Res = await $.ajax({
            url: '/SalesCustomReport/GetColumnName',
            type: 'POST',
            dataType: 'json'
        });

        if (Res.success) {

            TabcolNameList = Res.data || [];

            console.log("TabcolNameList:", TabcolNameList);

            let selectedType = $('input[name="EYDate"]:checked').val();

            if (selectedType) {
                LoadAvailableTables(selectedType);
            }

        }


        else {

            console.log("Error:", Res.message);
            TabcolNameList = [];

        }

    }
    catch (error) {

        console.log("Error fetching table data:", error);

    }

}



function LoadAvailableTables(type) {

    let filteredData = TabcolNameList.filter(item =>

        item.TYPE &&
        item.TYPE.toUpperCase() === type.toUpperCase()

    );

    let html = '';

    if (filteredData.length === 0) {

        html = `
            <tr>
                <td colspan="2" class="text-center text-muted py-3">
                    <i class="fa fa-info-circle me-1"></i>
                    No tables available
                </td>
            </tr>`;

    }
    else {

        filteredData.forEach(item => {

            let code = String(item.CODE);

            // RESTORE PREVIOUS CHECKBOX STATE
            let isChecked = CheckedTableCodes.has(code) ? 'checked' : '';

            html += `
                <tr data-code="${code}"
                    data-table="${escapeHtml(item.TABLE_NAME)}">

                    <td title="${escapeHtml(item.ALIAS_NAME)}">

                        <div class="fw-semibold">
                            ${escapeHtml(item.ALIAS_NAME)}
                        </div>

                        <small class="text-muted">
                            ${escapeHtml(item.TABLE_NAME)}
                        </small>

                    </td>

                    <td class="text-center">

                        <input type="checkbox"
                               class="form-check-input chkSelectTable"
                               value="${code}"
                               data-code="${code}"
                               data-table="${escapeHtml(item.TABLE_NAME)}"
                               data-type="${escapeHtml(item.TYPE)}"
                               data-alias="${escapeHtml(item.ALIAS_NAME)}"
                               ${isChecked}>

                    </td>

                </tr>`;

        });

    }

    $('#tblSelectTable tbody').html(html);

}
function escapeHtml(value) {

    return $('<div>').text(value ?? '').html();

}