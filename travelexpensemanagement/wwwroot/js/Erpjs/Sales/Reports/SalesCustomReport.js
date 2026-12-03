
var globalVars = window.globalVariables || {};

let LoginDate = globalVars.LoginDate;
var controllerName = window.location.pathname.split('/')[1];

let TabcolNameList = [];
let colNameList = [];


// Store checkbox selections between category changes
let CheckedTableCodes = new Set();
let tablename = [];
$(document).ready(async function () {

    // SET DEFAULT DATES
    SetFYDate('DtFromDate', LoginDate);
    SetFYDate('DtToDate', LoginDate);

    // FETCH TABLE DATA
    await FetchTabcolName();
    await FetchcolName();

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

            let alreadyExists = $('#tblSelectedTable tbody tr').filter(function () {
                return String($(this).attr('data-code')) === String(code);
            }).length > 0;

            if (alreadyExists) {
                return;
            }

            tablename.push(tableName);

            let html = `
            <tr data-code="${escapeHtml(code)}"
                data-table="${escapeHtml(tableName)}"
                data-type="${escapeHtml(type)}">

                <td>
                    <span class="fw-semibold"> ${escapeHtml(tableName)}  </span>
                </td>
                <td>
                    <span class="fw-semibold"> ${escapeHtml(aliasName)}  </span>               
                </td>


            </tr>
        `;

            $('#tblSelectedTable tbody').append(html);

        });

        // Load selected table columns
        LoadSelectedTableColumns();

        console.log("Selected Tables:", tablename);
        console.log("Selected Columns:", colNameList);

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

            colNameList = Res.data || [];

            console.log("TabcolNameList:", colNameList);     
        }

        else {

            console.log("Error:", Res.message);
            colNameList = [];

        }

    }
    catch (error) {

        console.log("Error fetching table data:", error);

    }

}

function LoadSelectedTableColumns() {

    let tbody = $('#tblSelectColumns tbody');

    tbody.empty();

    if (!tablename || tablename.length === 0) {
        return;
    }

    let selectedColumns = colNameList.filter(function (item) {
        return tablename.includes(item.table_name);
    });

    if (selectedColumns.length === 0) {

        tbody.append(`
            <tr>
                <td colspan="3" class="text-center text-muted">
                    No columns found.
                </td>
            </tr>
        `);

        return;
    }




    selectedColumns.forEach(function (item, index) {

        console.log("item", item);

        


        let html = `
            <tr data-table="${escapeHtml(item.table_name)}" data-column="${escapeHtml(item.column_name)}">      

                <td>
                 <span class="fw-semibold">  ${escapeHtml(item.ALIAScolumnname)} </span>
                </td>

                <td class="text-center"> <input type="checkbox" class="chkSelectColumn" data-table="${escapeHtml(item.table_name)}" data-column="${escapeHtml(item.column_name)}"> </td>

                <td>  <span class="fw-semibold">  ${escapeHtml(item.table_name)} </span>
                </td>

            </tr>
        `;

        tbody.append(html);

    });

    $('#chkSelectAllColumns').prop('checked', false);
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