var controllerName = window.location.pathname.split('/')[1];

const urlParams = new URLSearchParams(location.search);
const rowId = parseInt(urlParams.get('id'));
const rowIdVType = urlParams.get('vtype');
let isReadOnly = urlParams.get('readOnly') === 'true';

let tenacityOptions = [];

let isLoadBySaudaNo = false;
let isLoadByIssueNo = false;
let isLoadOnEdit = false;

let DBTableName = "ORDER1";

let pubDefSSINSO;

let compCode = "";
let yearCode = "";
let branchCode = "";
let companyName = "";
let add1 = "";
let add2 = "";
let db = "";

$(async function () {
    try {
        checkPermissionForEntryPage(controllerName);

        getGlobalValues();

        await Promise.all([
            bindHeaderDropdowns(),
            loadTaxOptions(),
            loadTenacityOptions()
        ]);

        currentDate = getCurrentDateYMD();
        $('#DtDocDate').val(currentDate);

        $('#TxtDelivery').val('SELF');

        if (rowId && !isNaN(rowId)) {
            $('#SaudaDetail').show();
            $('#ddlStatus').prop('disabled', false);
            await GetDocData();
            checkApprovalStatus(rowIdVType, rowId, DBTableName);
        } else {
            GetVNo();
            addNewRowBelow();
        }

        wireEvents();

        wireDeliveryPlanEvents();

        toggleDate();
    } catch (error) {
        console.error(error);
        showToast('Failed to load document types: ' + error.message, { type:"error" });
    }
});


//=============GENERATE VNO=================
async function GetVNo() {
    try {
        const res = await fetch('/DOrder/GetVNo');
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        const data = await res.json();
        if (!data.v_NO) throw new Error('Response missing v_NO');
        $('#NumDocNo').val(data.v_NO);

        pubDefSSINSO = data.pubDefSSINSO;
    }
    catch (e) {
        showToast('Error loading Document Number: ' + e.message, { type: "warning" });
    }
}


//=============DROPDOWN=================
async function bindHeaderDropdowns() {
    return Promise.all([
        bindDropdown("DOrder", "saudano", '#ddlSaudaNo', '--Select Sauda--', null, null, false, null, true),
        bindDropdown("DOrder", "paymentterm", '#ddlPaymentTerm', '--Select Payment Term--', null, null, false, null, true),
        bindDropdown("DOrder", "issueno", '#ddlIssueNo', '--Select Issue--', null, null, false, null, true),
        bindDropdown("DOrder", "billtoshipto", '#ddlBillTo', '--Select Bill To--', null, null, false, null, true),
        bindDropdown("DOrder", "billtoshipto", '#ddlShipTo', '--Select Ship To--', null, null, false, null, true),
        bindDropdown("DOrder", "packingno", '#ddlPackingNo', '--Select Packing--', null, null, false, null, true),
        bindDropdown("DOrder", "status", '#ddlStatus', '--Select Status--', null, null, true, null, false),
        bindDropdown("DOrder", "prodtype", '#ddlProdType', '--Select Prod Type--', null, null, false, null, false),
        bindDropdown("DOrder", "formtype", '#ddlFormType', '--Select Form Type--', null, null, false, null, false),
    ]);
}
async function loadTaxOptions() {
    try {
        const response = await $.ajax({
            url: '/DOrder/GetDropdown',
            type: 'GET',
            data: {
                type: 'tax',
                data: $('#txtstation').val()
            },
            dataType: 'json'
        });

        const $dropdown = $('#ddlTaxType'); 
        $dropdown.empty();
        $dropdown.append(new Option('--Select--', ''));

        (response || []).forEach(item => {
            const option = new Option(item.text, item.value);

            $(option)
                .attr('data-cgst-per', item.CGST_PER ?? 0)
                .attr('data-sgst-per', item.SGST_PER ?? 0)
                .attr('data-igst-per', item.IGST_PER ?? 0)
                .attr('data-tds-per', item.TDS_PER ?? 0)
                .attr('data-tcs-per', item.TCS_PER ?? 0)
                .attr('data-oth-per', item.OTH_PER ?? 0);

            $dropdown.append(option);
        });

        $dropdown.trigger('change');

    } catch (error) {
        console.error("Error loading tax options:", error);
    }
}
function loadItemList(dropdownId, dropdownParent = null) {
    const ddl = $(dropdownId);
    if (!ddl.length) return;
    if (ddl.hasClass('select2-hidden-accessible')) return;

    ddl.select2({
        placeholder: "-- Select --",
        allowClear: true,
        minimumInputLength: 0,
        dropdownParent: dropdownParent ? $(dropdownParent) : undefined,
        ajax: {
            url: '/DOrder/GetItemList',
            dataType: 'json',
            delay: 250,
            global: false,
            data: function (params) {
                return {
                    searchTerm: params.term || "",
                    page: params.page || 1
                };
            },
            processResults: function (data, params) {
                params.page = params.page || 1;

                const results = data.data.map(item => ({
                    id: item.Value,
                    text: item.Text
                }));

                return {
                    results: results,
                    pagination: {
                        more: (params.page * 30) < data.totalCount
                    }
                };
            },
            cache: true
        }
    });
    ddl.on('select2:open', function () {

        setTimeout(function () {
            const searchBox = document.querySelector('.select2-container--open .select2-search__field');
            if (searchBox) searchBox.focus();
        }, 0);
    });
}
function setSelect2Value(selector, value, text) {
    const $ddl = $(selector);
    if (!$ddl.length || value == null) return;
    const option = new Option(text || '', value, true, true);
    $ddl.append(option).trigger('change');
}
function loadTenacityOptions() {
    return $.ajax({
        url: '/DOrder/GetDropdown',
        type: 'GET',
        dataType: 'json',
        data: { type: 'tenacity' },
        success: function (data) {

            tenacityOptions = '<option selected disabled value="">-Select Tenacity-</option>';

            $.each(data, function (index, item) {
                tenacityOptions += `<option value="${item.value}" 
                    data-tenacity-cat="${item.TENACITY_CAT || ''}" 
                    data-tenacity-catcode="${item.TENACITY_CATCODE || ''}">
                    ${item.text}
                </option>`;
            });
        },
        error: function (xhr, status, error) {
            console.error("Tenacity Load failed: " + error);
            tenacityOptions = '';
        }
    });
}
function initSelect2($ddl) {
    if (!$ddl.length) return;

    // Already initialized
    if ($ddl.hasClass('select2-hidden-accessible')) return;

    $ddl.select2({
        placeholder: '-- Select --',
        allowClear: true
    });

    $ddl.on('select2:open', function () {
        setTimeout(function () {
            const searchBox = document.querySelector('.select2-container--open .select2-search__field');
            if (searchBox) searchBox.focus();
        }, 0);
    });
}


//=================EVENTS=================
function wireEvents() {
    //--------- Item Change ---------
    $('#tblDeliveryOrderEntry').on("change", ".item-name", function () {
        if (isLoadBySaudaNo || isLoadByIssueNo || isLoadOnEdit) return;
        const currentSelect = $(this).closest('tr').find('.item-name')[0];
        //Duplicate
        if (checkDuplicateItems(currentSelect, '#tblDeliveryOrderEntry')) return;

        const $row = $(this).closest("tr");
        $row.find(".item-code").val($(this).val() || "");
    });

    //---------- Delete Row Button Click -----------
    $('#tblDeliveryOrderEntry').on('click', '.btn-delete-action', async function () {
        const $tbody = $('#tblDeliveryOrderEntry tbody');
        const $row = $(this).closest('tr');

        const itemCode = parseInt($row.find('.item-code').val()) || 0;
        const docNo = parseInt($('#NumDocNo').val()) || 0;

        if (itemCode > 0) {
            try {
                const response = await $.ajax({
                    url: '/DOrder/CheckItemSold',
                    type: 'GET',
                    dataType: 'json',
                    data: { itemCode, docNo }
                });

                console.log("Delete response: ", response);

                if (!response.status) {
                    showToast(response.message || 'Unable to check item status.', { type: 'error' });
                    return;
                }

                if (response.data) {
                    const itemName = $row.find('.item-name option:selected').text() || 'This item';

                    await Swal.fire({
                        icon: 'warning',
                        title: 'Cannot Delete',
                        text: `${itemName} is already Sold, You Cannot delete this Item.`,
                        confirmButtonText: 'OK'
                    });
                    return;
                }
            }
            catch (error) {
                console.error('Delete Row Error:', error);
                showToast('Unable to delete item.', { type: 'error' });
                return;
            }
        }

        $row.remove();

        const $lastRow = $tbody.find('tr:last');

        if ($lastRow.length && $lastRow.find('.btn-add-action').length === 0) {
            $lastRow.find('.action-wrap').append(`
            <button type="button" class="act-btn add btn-add-action" title="Add Row">
                <i class="fa fa-plus-circle"></i>
            </button>
        `);
        }

        if ($tbody.find('tr').length === 0) addNewRowBelow();

        CalculateTotalNosQty();

    });

    //---------- Add Row Button Click -----------
    $('#tblDeliveryOrderEntry').on('click', '.btn-add-action', async function () {
        const currentSelect = $(this).closest('tr').find('.item-name')[0];
        //Duplicate
        if (checkDuplicateItems(currentSelect, '#tblDeliveryOrderEntry')) return;

        await addNewRowBelow();
    });

    //--------- Sauda No Change ---------
    $(document).on('change', '#ddlSaudaNo', async function () {
        const saudaNo = $(this).val();
        try {
            const saudaList = await $.ajax({
                url: '/DOrder/GetSaudaDataList',
                type: 'GET',
                dataType: 'json',
                data: { saudaNo: saudaNo }
            });
            console.log("Full response:", saudaList);
            console.log("Data:", saudaList.data);
            await fillISaudaBySaudaNo(saudaList.data);
            await showSaudasDetails(saudaList.data);

            const result = await Swal.fire({
                title: 'Calculate Sauda Rate?',
                text: 'Do you want to calculate Sauda Rate?',
                icon: 'question',
                showCancelButton: true,
                confirmButtonText: 'Yes',
                cancelButtonText: 'No'
            });

            if (result.isConfirmed) {
                await getSaudaRate();
            }
        } catch (error) {
            console.error('Error loading Sauda data:', error);
        }
    });

    //--------- Bill From List Change --------
    $('#ddlBillTo').on('change', function () {
        if (isLoadOnEdit) return;

        const billFromCode = $(this).val();
        bindDropdown("DOrder", "address", '#ddladdressL1', '', null, null, true, billFromCode, false).then(function (data) {
            if (data && data.length > 0) {
                $('#ddladdressL1').val(data[0].value).trigger('change');
            }
        })

        if (isLoadBySaudaNo) return;
        clearControlsOnBillChange();
        $('#ddlShipTo').val(billFromCode).trigger('change');
    });

    //--------- Ship From List Change --------
    $('#ddlShipTo').on('change', function () {
        if (isLoadOnEdit) return;

        const billFromCode = $(this).val();
        bindDropdown("DOrder", "address", '#ddlShipaddressL1', '', null, null, true, billFromCode, false).then(function (data) {
            if (data && data.length > 0) {
                $('#ddlShipaddressL1').val(data[0].value).trigger('change');
            }
        });

        if (isLoadBySaudaNo) return;

        $('#TxtAddressShipL1').val('');
        $('#TxtAddressShipL2').val('');
        $('#TxtAddressShipL3').val('');
        $('#NumShipPincode').val('');
        $('#TxtShipGST').val('');
        $('#NumContactNo').val('');
    });

    //---------- Bill Address Change ----------
    bindAddressChange({
        addressSelector: '#ddladdressL1',
        partySelector: '#ddlBillTo',
        add1Selector: '#TxtAddressL1',
        add2Selector: '#TxtAddressL2',
        add3Selector: '#TxtAddressL3',
        gstSelector: '#TxtGSTNo',
        pincodeSelector: '#NumPincode',
        citySelector: '#ddlCity',
        mobileSelector: '#NumMobile',
        isBillChange: true
    });

    //---------- Ship Address Change -----------
    bindAddressChange({
        addressSelector: '#ddlShipaddressL1',
        partySelector: '#ddlShipTo',
        add1Selector: '#TxtAddressShipL1',
        add2Selector: '#TxtAddressShipL2',
        add3Selector: '#TxtAddressShipL3',
        gstSelector: '#TxtShipGST',
        pincodeSelector: '#NumShipPincode',
        citySelector: '#ddlShipCity',
        mobileSelector: '#NumContactNo'
    });

    //---------- Save button click -----------
    $('#btn-save').on('click', async function (e) {
        e.preventDefault();
        try {
            const isValid = await Validate();
            if (!isValid) return;
            await SaveData();
        }
        catch (error) {
            console.error("Save Error:", error);
            showToast(error.message || error.toString(), {type:"error"});
        }
    });

    //---------- Load Issue Data Button Click ----------
    $('#btnLoadIssueData').on('click', async function () {
        const issueNo = ($('#ddlIssueNo').val() || '').trim();
        console.log("issue no: ", issueNo);
        await LoadIssueData(issueNo);
    })

    //---------- Load Packing Data Button Click ----------
    $('#btn_loadpacking').on('click', async function () {
        const saudaNo = $('#ddlSaudaNo').val();
        if (!saudaNo) {
            setInvalid($('#ddlSaudaNo'), "Please select Sauda first.");
            return;
        }

        const packingNo = $('#ddlPackingNo').val();

        if (packingNo) {
            const result = await Swal.fire({
                title: 'Question',
                text: 'Do you want to load Packing Data?',
                icon: 'question',
                showCancelButton: true,
                confirmButtonText: 'Yes',
                cancelButtonText: 'No'
            });
            if (result.isConfirmed) {
                await loadPackingDetail(packingNo);
            }

        }

        else {
            const result = await Swal.fire({
                title: 'Question',
                text: 'Do you want to load only Sale Data?',
                icon: 'question',
                showCancelButton: true,
                confirmButtonText: 'Yes',
                cancelButtonText: 'No'
            });
            if (result.isConfirmed) {
                await loadPackingDetail('');
            }
        }
    });

    //---------- Grid cell changes ----------
    $('#tblDeliveryOrderEntry tbody').on("change blur", "input, select", async function () {
        if (isLoadOnEdit || isLoadBySaudaNo) return;

        try {
            const $cell = $(this);
            const $row = $cell.closest("tr");
            const rowIndex = $row.index();

            if ($cell.hasClass("nos") || $cell.hasClass("weight")) {
                await CalculateAmt();
                CalculateTotalNosQty();
            }
        }
        catch (ex) {
            console.error("CellEndEdit()", ex);
            showToast(ex.toString(), { type: "error" });
        }
    });

    //---------- Tenacity dropdown change ----------
    $(document).on('change', '.tenacity', function () {
        const selectedOption = $(this).find(':selected');
        const row = $(this).closest('tr');

        let tenacityGroup = selectedOption.data('tenacity-cat') || '';
        let tenacityCatCode = selectedOption.data('tenacity-catcode') || '';

        row.find('.tenacity-group').val(tenacityGroup);
        row.find('.tenacity-category-code').val(tenacityCatCode);
    });

}
function clearControlsOnBillChange() {
    //Bill Details
    $('#TxtAddressL1').val('');
    $('#TxtAddressL2').val('');
    $('#TxtAddressL3').val('');
    $('#ddlCity').val('');
    $('#TxtGSTNo').val('');
    $('#NumPincode').val('');
    $('#NumMobile').val('');

    //Ship Details
    $('#TxtAddressShipL1').val('');
    $('#TxtAddressShipL2').val('');
    $('#TxtAddressShipL3').val('');
    $('#ddlShipCity').val('');
    $('#TxtShipGST').val('');
    $('#NumShipPincode').val('');
    $('#NumContactNo').val('');
}
function bindAddressChange({ addressSelector, partySelector, add1Selector, add2Selector, add3Selector, gstSelector, pincodeSelector,
    citySelector, mobileSelector, isBillChange = false }) {
    $(addressSelector).on('change', async function () {

        if (isLoadBySaudaNo) return;

        const $address = $(this);
        let addressId = $address.val();

        if (!addressId) {
            $address.prop('selectedIndex', 0);
            addressId = $address.val();
        }

        const code = $(partySelector).val();
        if (code && code > 0) {
            try {
                const response = await $.ajax({
                    url: '/DOrder/GetPartyAddress',
                    type: 'GET',
                    data: { code, addressId }
                });

                const address = response.data[0];
                console.log("address details on bill/ship change: ", address);
                $(add1Selector).val(address.add1);
                $(add2Selector).val(address.add2);
                $(add3Selector).val(address.add3);
                $(gstSelector).val(address.gstin);
                $(pincodeSelector).val(address.pincode);
                $(mobileSelector).val(address.mobile);

                bindDropdown("DOrder", "city", citySelector, '--Select city--', address.cityCode, null, false, null, false)

                // Party address changed
                if (isBillChange) {
                    $('#ddlShipTo').val(code).trigger('change');
                    await bindDropdown("DOrder", "address", '#ddlShipaddressL1', '', null, null, true, code, false);
                    $('#ddlShipaddressL1').val(addressId).trigger('change');
                }
            } catch (error) {
                showToast('Error loading address', { type: "error" });
            }
        }

    });
}


//=============Add Footer Rows==========
function createRowHtml(data = {}) {
    return `
        <tr class="no-border-input">
            <td><input class="form-control form-control-sm item-code" type="number" value="${data.iteM_CODE || data.ITEM_CODE || ''}" readonly/></td>
            <td><select class="form-control form-control-sm item-name"></select></td>
            <td><input class="form-control form-control-sm nos" type="number" value="${data.nos || data.NOS || ''}"/></td>
            <td><input class="form-control form-control-sm weight" type="number" value="${data.qty || data.QTY || ''}" oninput="SetMaxlength(this, 16, 4);"/></td>
            <td><input class="form-control form-control-sm rate" type="number" value="${data.rate || data.RATE || ''}" oninput="SetMaxlength(this, 16, 4);"/></td>
            <td>
                <select class="form-control form-control-sm tenacity">${tenacityOptions}</select>

                <input type="hidden" class="tenacity-group" value="${data.TENACITY_TYPE || data.tenacitY_TYPE || ''}"/>
                <input type="hidden" class="tenacity-category-code" value="${data.TENACITY_GRPCODE || data.tenacitY_GRPCODE || ''}"/>
            </td>
           
            <td>
                <div class="erppage-datebox">
                    <input type="date" class="erppage-input erppage-dateinput delivery-date" value="${currentDate}">
                    <label class="erppage-checkbox-inside">
                        <input type="checkbox" class="erppage-checkbox-input delivery-date-check">
                    </label>
                </div>
            </td>
            <td><input class="form-control form-control-sm remarks" type="text" value="${data.remarks || data.REMARKS || ''}"/></td>
            <td class="action-col">
                <div class="action-wrap">
                    <button type="button" class="act-btn delete btn-delete-action" title="Delete Row"><i class="fa fa-trash"></i></button>
                    <button type="button" class="act-btn add btn-add-action" title="Add Row"><i class="fa fa-plus-circle"></i></button>
                </div>
            </td>
        </tr>
    `;
}
async function addNewRowBelow(data = null) {
    data = data || {};

    // Remove add button from previous last row
    const $previousLastRow = $("#tblDeliveryOrderEntry tbody tr:last");
    $previousLastRow.find(".btn-add-action").remove();

    let rowHtml = createRowHtml(data);
    $("#tblDeliveryOrderEntry tbody").append(rowHtml);

    const $lastRow = $("#tblDeliveryOrderEntry tbody tr:last");

    // Delivery Date
    setDateControl(data.DELIVERY_DATE || data.delDate, $lastRow.find(".delivery-date"), $lastRow.find(".delivery-date-check"));

    // Item Dropdown
    const itemName = $lastRow[0].querySelector(".item-name");
    loadItemList(itemName);

    setSelect2Value(itemName, data.iteM_CODE || data.ITEM_CODE, data.iteM_NAME || data.ITEM_NAME);

    // Tenacity
    $tenacity = $lastRow.find(".tenacity");
    initSelect2($tenacity);

    $tenacity.val(data.TENACITY_CODE || data.tenacitY_CODE || '').trigger('change');

    toggleDate();

}


//============Date Controls===========
function toggleDate() {

    $('.erppage-checkbox-input').each(function () {

        const chk = $(this);
        const dateInput = chk.closest('.erppage-datebox').find('input[type="date"]');

        if (!dateInput.length) return;

        // Initial state
        dateInput.prop('disabled', !chk.is(':checked'));

        // Toggle on change
        chk.on('change', function () {
            dateInput.prop('disabled', !this.checked);
        });

    });

}
function setDateControl(dateValue, dateInputId, checkBoxId) {
    if (!dateValue || dateValue === "") {
        const currentDate = getCurrentDateYMD();
        $(dateInputId).val(currentDate);
        $(dateInputId).prop('disabled', true);
        $(checkBoxId).prop('checked', false);
    } else {
        $(dateInputId).val(formatDateYMD(dateValue));
        $(dateInputId).prop('disabled', false);
        $(checkBoxId).prop('checked', true);
    }
}
function parseNullableDate(dateStr) {
    if (!dateStr) return null;
    const date = new Date(dateStr);
    return isNaN(date.getTime()) ? null : date.toISOString();
}
function getOptionalDate(checkboxSelector, dateSelector) {
    return $(checkboxSelector).is(':checked') ? (parseNullableDate($(dateSelector).val()) || null) : null;
}


//==============Sauda Details===============
async function fillISaudaBySaudaNo(datatable) {
    try {
        isLoadBySaudaNo = true;
        const data = datatable[0];
        console.log(data);
        $('#ddlBillTo').val(data.PARTY_CODE).trigger('change');
        $('#TxtAddressL1').val(data.ADD1);
        $('#TxtAddressL2').val(data.ADD2);
        $('#TxtAddressL3').val(data.ADD3);
        $('#TxtGSTNo').val(data.GSTIN);
        $('#NumMobile').val(data.PHONE);
        $('#NumPincode').val(data.PINCODE);

        $('#ddlShipTo').val(data.PARTY_CODE).trigger('change');
        $('#TxtAddressShipL1').val(data.ADD1);
        $('#TxtAddressShipL2').val(data.ADD2);
        $('#TxtAddressShipL3').val(data.ADD3);
        $('#TxtShipGST').val(data.GSTIN);
        $('#NumContactNo').val(data.PHONE);
        $('#NumShipPincode').val(data.PINCODE);

        bindDropdown("DOrder", "city", '#ddlCity, #ddlShipCity', '--Select city--', data.CITY_CODE, null, false, null, false)

        $('#ddlPaymentTerm').val(data.PAYTERM_CODE || '').trigger('change');

        $('#TxtDelivery').val(data.PARTY_TO || 'SELF');

        const $tbody = $('#tblDeliveryOrderEntry tbody');
        // Check whether grid already has records
        const hasRecords = $tbody.find('tr').toArray().some(row => {
            const itemCode = $(row).find('.item-code').val();
            return itemCode && itemCode.trim() !== '';
        });


        if (hasRecords) {

            const result = await Swal.fire({
                title: 'Existing Items Found',
                text: 'The grid already contains items. Do you want to remove them and load the Sauda item?',
                icon: 'warning',
                showCancelButton: true,
                confirmButtonText: 'Yes, Replace',
                cancelButtonText: 'No, Keep Existing',
                reverseButtons: true
            });

            // User clicked Cancel / No
            if (!result.isConfirmed) {
                return;
            }
        }

        // Grid is empty OR user confirmed replacement
        $tbody.empty();
        addNewRowBelow(data);

        CalculateTotalNosQty();

    }
    finally {
        isLoadBySaudaNo = false;
    }
}
async function showSaudasDetails(datas) {
    const data = datas[0];
    console.log("sauda details", data);
    $('#TxtParty').val(data.Party);
    if (data.SHORTNAME !== "" || data.SHORTNAME !== null) {
        $('#TxtItemName').val(data.SHORTNAME ?? '');
    }
    else {
        $('#TxtItemName').val(data.ITEM_NAME ?? '');
    }
    $('#NumQuantity').val(data.QTY);
    $('#NumRate').val(data.RATE);
    $('#TxtTenaCity').val(data.TENACITY_GRP);
}


//==============Issue Details===============
async function LoadIssueData(issueNo) {
    try {
        isLoadByIssueNo = true;
        const issueList = await $.ajax({
            url: '/DOrder/GetIssueDetails',
            type: 'GET',
            dataType: 'json',
            data: { issueNo: issueNo }
        });

        console.log("Full response:", issueList);
        console.log("Data:", issueList.data);

        const $tbody = $('#tblDeliveryOrderEntry tbody');
        $tbody.empty();
        if (!issueList?.data?.length) {
            addNewRowBelow();
            return;
        }

        // Add every item as a row
        issueList.data.forEach(item => {
            addNewRowBelow(item);
        });

        CalculateTotalNosQty();

    } catch (error) {
        addNewRowBelow();
        console.error('Error loading Issue data:', error);
    }
    finally {
        isLoadByIssueNo = false;
    }
}


//==============Packing Details===============
async function loadPackingDetail(packingNo) {
    try {
        const vno = parseInt($('#NumDocNo').val()) || 0;

        const response = await $.ajax({
            url: '/DOrder/GetPackingDetail',
            type: 'GET',
            dataType: 'json',
            data: {
                vno: vno,
                packingNo: packingNo
            }
        });

        console.log('Packing Detail Response:', response);

        if (!response.status) {
            showToast(response.message || 'Packing data load failed.', {type:"error"});
            return;
        }

        const $tbody = $('#tblDeliveryOrderEntry tbody');
        $tbody.empty();
        if (!response?.data?.length) {
            return;
        }

        // Add every item as a row
        response.data.forEach(item => {
            addNewRowBelow(item);
        });

        CalculateTotalNosQty();

    } catch (error) {
        console.error('Error loading packing detail:', error);
        showToast('Failed to load packing detail.', {type:"error"});
    }
}


//==============CALCULATION===============
function CalculateTotalNosQty() {
    let totalNos = 0;
    let totalQty = 0;

    $("#tblDeliveryOrderEntry tbody tr").each(function () {
        totalNos += parseFloat($(this).find(".nos").val()) || 0;
        totalQty += parseFloat($(this).find(".weight").val()) || 0;
    });

    $("#NumTotalNos").val(totalNos);
    $("#NumTotalQty").val(totalQty);
}


//==============Linked Orders===============
async function getLinkedOrders() {
    try {
        const saudaNo = $('#ddlSaudaNo option:selected').text();
        const orderList = await $.ajax({
            url: '/DOrder/GetLinkedOrders',
            type: 'GET',
            dataType: 'json',
            data: { saudaNo: saudaNo }
        });

        console.log("Full response:", orderList);
        console.log("Data:", orderList.data);
        bindOrderList(orderList.data);

    } catch (error) {
        console.error('Error loading Sauda data:', error);
    }
}
function bindOrderList(data) {

    const $tbody = $('#tblLinkedOrderModal tbody');
    $tbody.empty();

    if (!Array.isArray(data) || data.length === 0) {
        $tbody.append(`
            <tr>
                <td colspan="7" class="text-center">No records found.</td>
            </tr>
        `);
        return;
    }

    data.forEach(item => {

        $tbody.append(`
            <tr>
                <td>${item.OrderNo ?? ''}</td>
                <td>${item.Party ?? ''}</td>
                <td>${item.ItemName ?? ''}</td>
                <td>${item.Quantity ?? 0}</td>
                <td>${item.Rate ?? 0}</td>
                <td>${item.Tenacity ?? ''}</td>
                <td>${item.TenacityGrp ?? ''}</td>
            </tr>
        `);

    });
}


//==============Calculate Rate===============
async function getSaudaRate() {
    const saudaNo = Number($('#ddlSaudaNo').find("option:selected").text()) || 0;
    const billToCode = Number($('#ddlBillTo').val()) || 0;
    const items = [];

    // GET GRID ITEMS
    $('#tblDeliveryOrderEntry tr').each(function () {
        const row = $(this);
        const itemCode = Number(row.find('.item-code').val()) || 0;

        if (itemCode <= 0) return;

        items.push({
            ItemCode: itemCode
        });
    });

    // VALIDATION
    if (saudaNo <= 0) {
        setInvalid($('#ddlSaudaNo'), 'Please enter Sauda No');
        return;
    }

    if (items.length === 0) {
        showToast('Please enter at least one item.', { type: "warning" });
        return;
    }

    // REQUEST
    const request = {
        SaudaNo: saudaNo,
        BillToCode: billToCode,
        Items: items
    };

    try {
        const response = await fetch('/DOrder/GetSaudaRate', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(request)
        });

        const result = await response.json();

        if (!response.ok || !result.status) {
            showToast(result.message || 'Unable to get Sauda Rate.', { type: "error" });
            return;
        }

        // UPDATE ONLY RATE
        const updatedItems = result.data?.items || [];

        $('#tblDeliveryOrderEntry tr').each(function () {
            const row = $(this);
            const itemCode = Number(row.find('.item-code').val()) || 0;

            if (itemCode <= 0) return;

            const item = updatedItems.find(x =>
                Number(x.itemCode ?? x.ItemCode) === itemCode
            );

            if (!item) return;

            row.find('.rate').val(
                Number(item.rate ?? item.Rate ?? 0).toFixed(2)
            );
        });

        console.log('Sauda Rate Response:', result);
    }
    catch (error) {
        console.error('GetSaudaRate Error:', error);
        showToast('Something went wrong while getting Sauda Rate.', { type: "error" });
    }
}
async function CalculateAmt() {
    try {

        const $rows = $("#tblDeliveryOrderEntry tbody tr");

        if ($rows.length === 0) return;

        for (let j = 0; j < $rows.length; j++) {

            const $row = $($rows[j]);

            const itemCode = parseInt($row.find(".item-code").val()) || 0;

            if (itemCode <= 0) continue;

            const response = await $.ajax({
                url: "/DOrder/GetCalculateAmtData",
                type: "GET",
                data: {
                    itemCode: itemCode
                },
                global: false
            });

            if (!response.success || !response.data) continue;

            console.log("GetCalculateAmtData data: ", response.data);

            const ldata = response.data;

            if (ldata.length === 0) continue;

            for (let i = 0; i < ldata.length; i++) {
                const data = ldata[i];

                const reportType = data.reportType || "";
                const saleRate = parseFloat(data.saleRate) || 0;
                const taxableRate = parseFloat(data.taxableRate) || 0;
                const netWt = parseFloat(data.netWt) || 0;
                const pubDefTonnageRate = data.pubDefTonnageRate || "";
                const pubDefWtCalconBales = data.pubDefWtCalconBales || "";


                // =================================================
                // pubDefTonnageRate = "Yes"
                // =================================================

                if (pubDefTonnageRate === "Yes") {

                    const qty = parseFloat($row.find(".weight").val()) || 0;
                    let amount = 0;

                    if (reportType === "Hessian") {
                        amount = (qty / saleRate) / 0.9144 * 100;
                    }
                    else if (reportType === "Fabric") {
                        amount = (qty / saleRate) * taxableRate;
                    }
                    else if (reportType === "Twine") {
                        amount = (qty / saleRate) / 10000;
                    }
                    else if (reportType === "Sacking") {
                        amount = (qty / saleRate) * 100;
                    }
                    else {
                        amount = qty / saleRate;
                    }
                    $row.find(".rate").val(amount.toFixed(2));
                }

                // =================================================
                // pubDefWtCalconBales = "Yes"
                // =================================================

                else if (pubDefWtCalconBales === "Yes") {
                    const nos = parseFloat($row.find(".nos").val()) || 0;
                    const weight = nos / netWt;
                    $row.find(".weight").val(weight.toFixed(2));
                }
            }
        }
    }
    catch (ex) {
        console.error("CalculateAmt()", ex);
    }
}


//==============Validations==============
async function Validate() {
    try {
        // Required Fields
        if (!validateRequiredField('#NumDocNo', 'Document No') || !validateRequiredField('#ddlBillTo', 'Customer Name')) {
            return false;
        }

        // Validate VDate
        const isValidVDate = await checkValidDate();
        if (!isValidVDate) {
            return false;
        }

        // Validate Sauda
        if ((pubDefSSINSO || '').toString().toUpperCase() === "YES") {
            if (!validateRequiredField('#ddlSaudaNo', 'Sauda No')) {
                return false;
            }
        }

        const $rows = $('#tblDeliveryOrderEntry tbody tr');
        const itemCodes = [];

        // Get Item Codes
        $rows.each(function () {
            const itemCode = parseInt($(this).find(".item-code").val()) || 0;

            if (itemCode !== 0) {
                itemCodes.push(itemCode);
            }
        });

        // Item Details
        if (itemCodes.length === 0) {
            showToast("Items Details should not be blank.", { type: "warning" });
            return false;
        }

        // Database validation for already sold items
        const response = await $.ajax({
            url: "/DOrder/ValidateData",
            type: "POST",
            contentType: "application/json",
            data: JSON.stringify({
                vNo: parseInt($("#NumDocNo").val()) || 0,
                itemCodes: itemCodes
            })
        });

        if (!response.success) {
            showToast(response.message, { type: "warning" });
            return false;
        }

        // Validate Grid Rows
        for (let i = 0; i < $rows.length; i++) {
            const $row = $($rows[i]);

            const itemCode = parseInt($row.find(".item-code").val()) || 0;

            if (itemCode === 0) {
                continue;
            }

            // Item Name
            const itemEl = $row.find(".item-name");

            if (!itemEl.val()) {
                setInvalid(itemEl, "Item Name Should not be Blank");
                return false;
            }

            // Weight
            const weightEl = $row.find(".weight");

            if (!weightEl.val()) {
                const itemName = itemEl.find("option:selected").text();

                setInvalid(weightEl, "Weight Should not be Blank of " + itemName);
                return false;
            }

            // Rate
            const RateEl = $row.find(".rate");

            if (!RateEl.val()) {
                const itemName = itemEl.find("option:selected").text();

                setInvalid(RateEl, "Rate Should not be Blank of " + itemName);
                return false;
            }

            // Tenacity

            const tenacityEl = $row.find(".tenacity");
            if (!tenacityEl.val()) {
                const itemCode = $row.find(".item-name").val();

                const mgroupType = await getMgroupType(itemCode);
                if (mgroupType && mgroupType.toUpperCase() === "FINISH") {
                    setInvalid(tenacityEl, "Tenacity Should not be Blank of " + itemEl.find("option:selected").text());
                    return false;
                }
            }
        }


        //---------Delivery Plan------------------

        if (isLoadOnEdit) {
            const isValidDeliveryPlan = await validateDeliveryPlan();

            if (!isValidDeliveryPlan) {
                return false;
            }
        }

        //---------Delivery Plan------------------

        return true;
    }
    catch (ex) {
        console.error("Validate()", ex);
        showToast(ex.toString(), { type: "error" });
        return false;
    }
}
async function checkValidDate() {
    const data = {
        vdate: $("#DtDocDate").val(),
        vno: $("#NumDocNo").val()
    };
    try {
        const response = await fetch('/DOrder/CheckValidDate', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(data)
        });
        const result = await response.json();
        if (result.status === false) {
            showToast(result.message, { type: "warning" });
            return false;
        }
        return true;
    } catch (error) {
        console.error("Error:", error);
        return false;
    }
}
async function getMgroupType(itemCode) {
    try {
        const response = await $.ajax({
            url: '/DOrder/GetMgroupType',
            type: 'GET',
            data: { itemCode: itemCode }
        });

        if (response.status) {
            return response.data;
        }

        return null;
    }
    catch (ex) {
        console.error("getMgroupType()", ex);
        return null;
    }
}
async function validateDeliveryPlan() {
    try {
        const items = [];

        $('#tblDeliveryOrderEntry tbody tr').each(function () {
            const $row = $(this);
            const itemCode = parseInt($row.find('.item-code').val()) || 0;
            const qty = parseFloat($row.find('.weight').val()) || 0;

            if (itemCode > 0) {
                items.push({
                    itemCode: itemCode,
                    qty: qty
                });
            }
        });

        const response = await $.ajax({
            url: '/DOrder/ValidateDeliveryPlan',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({
                vType: 'SORD',
                vNo: parseInt($('#NumDocNo').val()) || 0,
                items: items
            })
        });

        if (!response.status) {
            showToast(response.message, { type: "warning" });
            return false;
        }

        return true;
    }
    catch (ex) {
        console.error("validateDeliveryPlan()", ex);
        showToast(ex.toString(), { type: "error" });
        return false;
    }
}


//==============Collect Data For Save & Update================
async function collectFormData() {
    const itemRecords = await collectOrder2Items();

    return {
        VNo: parseIntSafe($('#NumDocNo').val()),
        VDate: toNullableDate($('#DtDocDate').val()),

        PartyCode: parseIntSafe($('#ddlBillTo').val()),
        ShipCode: parseIntSafe($('#ddlShipTo').val()),

        DiscAmt: parseFloatSafe($('#NumOtherDiscount').val()),
        
        PaytermCode: parseIntSafe($('#ddlPaymentTerm').val()),

        SaudaType: "SAUD",
        SaudaNo: parseIntSafe($('#ddlSaudaNo option:selected').text()),
        DeliveryPeriod: toNullableString($('#TxtDeliveryPeriod').val()),
        DeliveryTo: toNullableString($('#TxtDelivery').val()),

        Remarks: toNullableString($('#TxtRemarks').val()),

        CDiscAmt: parseFloatSafe($('#NumCashDiscount').val()),

        BillAdd1: toNullableString($('#TxtAddressL1').val()),
        BillAdd2: toNullableString($('#TxtAddressL2').val()),
        BillAdd3: toNullableString($('#TxtAddressL3').val()),
        BillCity: parseIntSafe($('#ddlCity').val()),
        BillPincode: toNullableString($('#NumPincode').val()),
        BillGst: toNullableString($('#TxtGSTNo').val()),

        ShipAdd1: toNullableString($('#TxtAddressShipL1').val()),
        ShipAdd2: toNullableString($('#TxtAddressShipL2').val()),
        ShipAdd3: toNullableString($('#TxtAddressShipL3').val()),
        ShipCity: parseIntSafe($('#ddlShipCity').val()),
        ShipPincode: toNullableString($('#NumShipPincode').val()),
        ShipGst: toNullableString($('#TxtShipGST').val()),

        PartyName: $('#ddlBillTo option:selected').text(),
        ShipName: $('#ddlShipTo option:selected').text(),

        Status: parseIntSafe($('#ddlStatus').val()),
        FormCode: parseIntSafe($('#ddlFormType').val()),
        TaxCode: parseIntSafe($('#ddlTaxType').val()),
        ItemType: toNullableString($('#ddlProdType').val()),
        SupplyType: toNullableString($('#ddlSupplyType').val()),
        TranType: toNullableString($('#ddlTranType').val()),
        VehicleNo: toNullableString($('#TxtTruckNo').val()),

        SaveOrUpdate: (!rowId || rowId === 0) ? "Save" : "Update",

        ItemRecords: itemRecords,
    };
}
async function collectOrder2Items() {
    const items = [];
    const saudaNo = parseIntSafe($('#ddlSaudaNo').val());

    $('#tblDeliveryOrderEntry tbody tr').each(function () {
        const $row = $(this);
        const itemCode = parseIntSafe($row.find('.item-code').val());

        if (!itemCode || itemCode === 0) return;

        items.push({

            ItemName: toNullableString($row.find('.item-name option:selected').text()),
            ItemCode: itemCode,

            NOS: parseIntSafe($row.find('.nos').val()),
            Qty: parseFloatSafe($row.find('.weight').val()),

            Rate: parseFloatSafe($row.find('.rate').val()),
            Amount: parseFloatSafe($row.find('.amount').val()),

            Remarks: toNullableString($row.find('.remarks').val()),

            DeliveryDate: getOptionalDate($row.find('.delivery-date-check'), $row.find('.delivery-date')),

            TenacityGrpCode: parseIntSafe($row.find('.tenacity-category-code').val()),
            TenacityType: toNullableString($row.find('.tenacity-group').val()),
            TenacityCode: parseIntSafe($row.find('.tenacity').val()),
            TenacityName: toNullableString($row.find('.tenacity  option:selected').text()),
        });
    });

    return items;
}
async function SaveData() {
    const tableData = await collectFormData();

    $.ajax({
        url: '/DOrder/CheckSaudaApproval',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(tableData),
        success: function (response) {

            if (!response.status) {
                showToast(response.message, { type: "error" });
                return;
            }

            console.log("Sauda approval resoponse: ", response);

            //tableData.fg = response.fg;

            if (response.isApprovalRequired) {
                Swal.fire({
                    title: 'Approval Required',
                    text: response.message,
                    icon: 'warning',
                    confirmButtonText: 'OK'
                }).then((result) => {
                    if (result.isConfirmed) {
                        SaveDOrder(tableData, response.fg);
                    }
                });
                return;
            }

            SaveDOrder(tableData, response.fg);
        },
        error: function () {
            showToast("SAUDA validation failed.", {type:"error"});
        }
    });
}
async function SaveDOrder(tableData, fg) {
    const payload = {
        POmodel: tableData,
        fg: fg
    };

    console.log("Sending payload:", payload);

    $.ajax({
        url: '/DOrder/SaveOrUpdateDOrder',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(payload),
        success: function (response) {

            console.log(response);

            if (!response?.status) {
                showToast(response?.message || "Save failed. Please try again.", { type: "error" });
                return;
            }
            const data = response.data || {};

            // Warning message
            if (data.isWarning) {
                showToast(data.warningMessage || response.message, { type: "warning" });
            }

            // Saving stopped: no success message, no redirect
            if (!data.isSaved) {
                return;
            }

            // Show success after warning
            setTimeout(() => {
                showToast(response.message || "Data saved successfully.", { type: "success" });
            }, data.isWarning ? 2000 : 0);

            // Redirect after messages
            setTimeout(() => {
                window.location.href = '/DOrder/Index?id=' +
                    encodeURIComponent($('#NumDocNo').val()) + '&vtype=SORD&readOnly=true';
            }, data.isWarning ? 4000 : 2000);

        },
        error: function () {
            showToast("Error occurred while saving. Please contact admin.", {type:"error"});
        }
    });
}


//==============Edit and View==============
async function GetDocData() {
    try {
        const response = await $.ajax({
            url: '/DOrder/GetDOrderRecordsById',
            type: 'GET',
            data: { id: rowId, vType: rowIdVType }
        });

        if (response.status) {
            console.log(response.header, response.detail);
            await fillFormFields(response)

        } else {
            showToast('No data returned.', {type:"error"});
        }
    } catch (error) {
        showToast('Failed to load data.', { type: "error" });
        console.error(error);
    }
}
async function fillFormFields(data) {
    if (!data || !Array.isArray(data.header) || data.header.length === 0) {
        toastr.error("Invalid or empty data");
        return;
    }

    try {
        isLoadOnEdit = true;

        const d = data.header[0];

        $('#NumDocNo').val(d.V_NO ?? '');
        $('#DtDocDate').val(d.V_DATE?.split('T')[0] ?? '');

        $('#ddlSaudaNo').val((d.SAUDA_TYPE ?? '') + (d.SAUDA_NO ?? '')).trigger('change');
        $('#ddlBillTo').val(d.PARTY_CODE).trigger('change');
        bindDropdown("DOrder", "address", '#ddladdressL1', '', null, null, true, d.PARTY_CODE, false);

        $('#TxtAddressL1').val(d.BILL_ADD1 ?? '');
        $('#TxtAddressL2').val(d.BILL_ADD2 ?? '');
        $('#TxtAddressL3').val(d.BILL_ADD3 ?? '');
        bindDropdown("DOrder", "city", '#ddlCity', '--Select city--', d.BILL_CITY, null, false, null, false);
        $('#NumPincode').val(d.BILL_PINCODE ?? '');
        $('#TxtGSTNo').val(d.BILL_GST ?? '');
        $('#NumMobile').val(d.BILL_MOB ?? '');
        $('#TxtDelivery').val(d.DELIVERY_TO ?? '');
        $('#TxtDeliveryPeriod').val(d.DELIVERY_PERIOD ?? '');

        $('#ddlShipTo').val(d.SHIP_CODE).trigger('change');
        bindDropdown("DOrder", "address", '#ddlShipaddressL1', '', null, null, true, d.SHIP_CODE, false);

        $('#TxtAddressShipL1').val(d.SHIP_ADD1 ?? '');
        $('#TxtAddressShipL2').val(d.SHIP_ADD2 ?? '');
        $('#TxtAddressShipL3').val(d.SHIP_ADD3 ?? '');
        bindDropdown("DOrder", "city", '#ddlShipCity', '--Select city--', d.SHIP_CITY, null, false, null, false)
        $('#NumShipPincode').val(d.SHIP_PINCODE ?? '');
        $('#TxtShipGST').val(d.SHIP_GST ?? '');
        $('#NumContactNo').val(d.SHIP_MOB ?? '');

        $('#ddlPaymentTerm').val(d.PAYTERM_CODE).trigger('change');
        $('#NumCashDiscount').val(d.CDISC_AMT ?? '');
        $('#ddlStatus').val(d.STATUS).trigger('change');
        $('#TxtRemarks').val(d.REMARKS ?? '');

        $('#NumOtherDiscount').val(d.DISC_AMT ?? '');

        $('#TxtParty').val(d.PARTY_NAME ?? '');
        if (d.SHORTNAME && d.SHORTNAME !== "") {
            $('#TxtItemName').val(d.SHORTNAME ?? '');
        }
        else {
            $('#TxtItemName').val(d.ITEM_NAME ?? '');
        }

        $('#NumQuantity').val(d.QTY ?? '');
        $('#NumRate').val(d.RATE ?? '');
        $('#TxtTenaCity').val(d.TENACITY_GRP ?? '');


        $('#ddlTaxType').val(d.TAX_CODE ?? '');
        $('#ddlProdType').val(d.ITEM_TYPE ?? '');
        $('#ddlSupplyType').val(d.SUPPLY_TYPE ?? '');
        $('#ddlTranType').val(d.TRAN_TYPE ?? '');
        $('#ddlFormType').val(d.FORM_CODE ?? '');
        $('#TxtTruckNo').val(d.VEHICLE_NO ?? '');




        if (Array.isArray(data.detail)) {
            $('#tblDeliveryOrderEntry tbody').empty();

            for (const item of data.detail) {
                await addNewRowBelow(item);
            }

            setExistingItemsReadonly(data.existingItems);
        }
    }
    catch (ex) {
        console.error(ex);
        showToast("Error in loading Data.", { type: "error" });
    }
    finally {
        isLoadOnEdit = false;
        if (isReadOnly) {
            setFormReadOnly();
        }

        CalculateTotalNosQty();
    }
}
function setExistingItemsReadonly(existingItems) {
    if (!Array.isArray(existingItems) || existingItems.length === 0)
        return;

    const existingItemCodes = new Set(
        existingItems.map(x => String(x.ITEM_CODE))
    );

    $('#tblDeliveryOrderEntry tbody tr').each(function () {
        const $row = $(this);
        const itemCode = String($row.find('.item-code').val() || '');

        if (existingItemCodes.has(itemCode)) {
            $row.find('.item-name').prop('disabled', true);
        }
    });
}
function setFormReadOnly() {
    const form = $('#DOrderForm');
    form.addClass('erppage-readonly');
    $('#btn-save').hide();
    $('#btnLoadIssueData, #btn_loadpacking, #btnCalcRate').prop('disabled', true).css({
        'pointer-events': 'none',
        'cursor': 'not-allowed'
    });

    $('#tblDeliveryOrderEntry .delivery-date-check').prop('disabled', true)

    $('#tblDeliveryOrderEntry .btn-delete-action, #tblDeliveryOrderEntry .btn-add-action')
        .prop('disabled', true)
        .css({
            'cursor': 'not-allowed'
        });
}


//===============Order Adjustment=========
async function GetOrderAdjustment() {
    try {
        const response = await $.ajax({
            url: '/DOrder/GetOrderAdjustment',
            type: 'GET',
            data: { ordNo: $('#NumDocNo').val() }
        });

        if (response.status) {
            bindOrderAdjustment(response.data);
        } else {
            toastr.error(response.message || 'No data found.');
        }
    }
    catch (error) {
        console.error(error);
        toastr.error('Failed to load order adjustment data.');
    }
}
function bindOrderAdjustment(data) {
    const $tbody = $('#tblOrderAdjustmentModal tbody');
    $tbody.empty();

    if (!Array.isArray(data) || data.length === 0) {
        $tbody.append(`<tr><td colspan="4" class="text-center">No records found</td></tr>`);
        return;
    }

    data.forEach(item => {
        $tbody.append(`
            <tr>
                <td>${item.billNo ?? ''}</td>
                <td>${item.billDate ?? ''}</td>
                <td>${item.itemName ?? ''}</td>
                <td>${item.quantity ?? 0}</td>
            </tr>
        `);
    });
}


//===============Delivery Plan============
function createDeliveryRowHtml(data = {}) {
    return `
        <tr class="no-border-input">

            <td><input class="form-control form-control-sm item-code" type="number" value="${data.iteM_CODE || data.ITEM_CODE || ''}" disabled /></td>
            <td><select class="form-control form-control-sm item-name"></select></td>
            <td>
                <div class="erppage-datebox">
                    <input type="date"
                           class="erppage-input erppage-dateinput delivery-plan-date" value="${currentDate}">

                    <label class="erppage-checkbox-inside">
                        <input type="checkbox" class="erppage-checkbox-input delivery-plan-date-check" >
                    </label>
                </div>
            </td>
            <td><input class="form-control form-control-sm quantity" type="number" value="${data.qty || data.QTY || ''}" /></td>
            <td><input class="form-control form-control-sm remarks" type="text" value="${data.remarks || data.REMARKS || ''}" /></td>
            <td class="action-col">
                <div class="action-wrap">
                    <button type="button" class="act-btn delete btn-delDelete-action" title="Delete Row"><i class="fa fa-trash"></i></button>
                    <button type="button" class="act-btn add btn-delAdd-action" title="Add Row"><i class="fa fa-plus-circle"></i></button>
                </div>
            </td>
        </tr>
    `;
}
async function addNewDeliveryRowBelow(data = null) {
    data = data || {};

    console.log("modal data: ", data);

    const $previousLastRow = $("#tblCreateDeliveryModal tbody tr:last");
    $previousLastRow.find(".btn-delAdd-action").remove();

    $("#tblCreateDeliveryModal tbody").append(createDeliveryRowHtml(data));

    const $lastRow = $("#tblCreateDeliveryModal tbody tr:last");

    setDateControl(
        data.deliveryDate || data.delDate,
        $lastRow.find(".delivery-plan-date"),
        $lastRow.find(".delivery-plan-date-check")
    );

    const $itemName = $lastRow.find(".item-name");

    loadItemList($itemName, "#CreateDeliveryModal");

    if (data.ItemCode || data.itemCode) {
        const itemCode = data.ItemCode || data.itemCode;
        const itemName = data.ItemName || data.itemName || "";

        $itemName.append(new Option(itemName, itemCode, true, true)).trigger("change");
    }

    toggleDate();
}

function wireDeliveryPlanEvents() {
    $("#CreateDeliveryModal").on("shown.bs.modal", async function () {
        this.style.setProperty('z-index', '1055', 'important');
        $('.modal-backdrop').last()[0]?.style.setProperty('z-index', '1050', 'important');

        $("#NumModalDocNo").val($("#NumDocNo").val());
        $("#DtModalDocDate").val($("#DtDocDate").val());

        const vNo = $("#NumDocNo").val();

        $("#tblCreateDeliveryModal tbody").empty();

        if (vNo) {
            await loadDispatchDeliveryPlan(vNo);
        } else {
            await addNewDeliveryRowBelow();
            toggleDate();
        }


    });

    //--------- Item Change ---------
    $('#tblCreateDeliveryModal').on("change", ".item-name", function () {
        if (isLoadBySaudaNo || isLoadByIssueNo || isLoadOnEdit) return;
        const currentSelect = $(this).closest('tr').find('.item-name')[0];
        //Duplicate
        if (checkDuplicateItems(currentSelect, '#tblCreateDeliveryModal')) return;

        const $row = $(this).closest("tr");
        $row.find(".item-code").val($(this).val() || "");

        setTimeout(() => {
            const $fields = $row.find("input:not(:disabled), select:not(:disabled), textarea:not(:disabled)")
                .filter(":visible");

            const currentIndex = $fields.index(this);
            const $nextField = $fields.eq(currentIndex + 1);

            if ($nextField.length) {
                $nextField.focus();
            }
        }, 0);
    });

    $('#tblCreateDeliveryModal').on('click', '.btn-delDelete-action', function () {
        const $tbody = $('#tblCreateDeliveryModal tbody');

        // Don't delete the last remaining row
        if ($tbody.find('tr').length === 1) return;

        $(this).closest('tr').remove();

        // Add + button to the new last row
        const $lastRow = $tbody.find('tr:last');

        if ($lastRow.length && $lastRow.find('.btn-delAdd-action').length === 0) {
            $lastRow.find('.action-wrap').append(`
            <button type="button" class="act-btn add btn-delAdd-action" title="Add Row">
                <i class="fa fa-plus-circle"></i>
            </button>
        `);
        }
    });

    $('#tblCreateDeliveryModal').on('click', '.btn-delAdd-action', async function () {
        const currentSelect = $(this).closest('tr').find('.item-name')[0];
        //Duplicate
        if (checkDuplicateItems(currentSelect, '#tblCreateDeliveryModal')) return;

        await addNewDeliveryRowBelow();
    });

    $(document).on('click', '#btn_dispatchsave', async function (e) {
        e.preventDefault();
        try {
            await SaveDeliveryPlan();
        }
        catch (ex) {
            console.error(ex);
            showToast("Error in saving delivery plan details.", { type: "error" });
        }
    });
}

async function collectDeliveryPlanItems() {
    const items = [];
    const vNo = parseIntSafe($('#NumModalDocNo').val());
    const vDate = toNullableDate($('#DtModalDocDate').val());

    $('#tblCreateDeliveryModal tbody tr').each(function () {
        const $row = $(this);
        const itemCode = parseIntSafe($row.find('.item-code').val());

        if (!itemCode || itemCode === 0) return;

        items.push({
            ItemName: toNullableString($row.find('.item-name option:selected').text()),
            ItemCode: itemCode,
            DeliveryDate: getOptionalDate($row.find('.delivery-plan-date-check'), $row.find('.delivery-plan-date')),
            Qty: parseFloatSafe($row.find('.quantity').val()),
            Remarks: toNullableString($row.find('.remarks').val()),
            v_no: vNo,
            V_DATE: vDate
        });
    });

    return items;
}
async function SaveDeliveryPlan() {
    const items = await collectDeliveryPlanItems();

    const isValid = validateDeliveryPlanItems(items);
    if (!isValid) return;

    if (!items.length) {
        showToast("Please add at least one item.", { type: "warning" });
        return;
    }

    console.log(items);

    $.ajax({
        url: '/DOrder/SaveDispatchDetails',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(items),
        success: function (response) {
            if (!response?.status) {
                showToast(response?.message || "Save failed. Please try again.", { type: "error" });
                return;
            }

            showToast(response.message || "Delivery Plan saved successfully.", { type: "success" });
            $("#CreateDeliveryModal").modal("hide");
        },
        error: function () {
            showToast("Error occurred while saving. Please contact admin.", { type: "error" });
        }
    });
}
function validateDeliveryPlanItems(items) {
    if (!items.length) {
        showToast("No Record in grid to save.", { type: "warning" });
        return false;
    }

    const orderDate = $('#DtModalDocDate').val();
    const orderDateObj = new Date(orderDate);

    for (const item of items) {
        if (!item.ItemCode) continue;

        const deliveryDate = new Date(item.DeliveryDate);

        if (deliveryDate < orderDateObj) {
            showToast(`Invalid delivery date of Item Code => ${item.ItemCode}. Delivery date cannot be less than Order Date.`, { type: "warning" });
            return false;
        }
    }

    return true;
}

async function loadDispatchDeliveryPlan(vNo) {
    try {
        const response = await $.ajax({
            url: '/DOrder/GetDispatchDeliveryPlan',
            type: 'GET',
            data: { vNo: vNo }
        });

        if (!response?.status) {
            showToast(response?.message || "Failed to load delivery plan.", { type: "error" });
            return;
        }

        const $tbody = $("#tblCreateDeliveryModal tbody");
        $tbody.empty();

        if (!response.data?.length) {
            await addNewDeliveryRowBelow();
            return;
        }

        for (const item of response.data) {
            await addNewDeliveryRowBelow(item);
        }
    }
    catch (ex) {
        console.error(ex);
        showToast("Error while loading delivery plan.", { type: "error" });
    }
}


//===============Duplicate============
function checkDuplicateItems(currentSelect, tableSelector) {

    const value = currentSelect.value;
    if (!value) return false;

    let duplicate = false;

    document.querySelectorAll(`${tableSelector} .item-name`).forEach(el => {
        if (el === currentSelect) return;
        if (el.value === value) duplicate = true;
    });

    if (duplicate) {
        $(currentSelect).addClass("is-invalid");
        showToast("Duplicate item found!", { type: "warning" });
    } else {
        $(currentSelect).removeClass("is-invalid");
    }

    return duplicate;
}


//===============SetMaxLength=========
function SetMaxlength(selector, precision, scale) {
    let value = $(selector).val();

    const integerDigits = precision - scale;

    const regex = new RegExp(
        `^\\d{0,${integerDigits}}(\\.\\d{0,${scale}})?$`
    );

    if (!regex.test(value)) {
        $(selector).val(value.slice(0, -1));
    }
}

//===============Report==============
async function getGlobalValues() {
    try {
        const response = await $.ajax({
            url: "/DOrder/GetGlobalValues",
            type: "GET",
            dataType: "json"
        });

        if (response.success) {
            const d = response.data;
            compCode = d.compCode;
            yearCode = d.yearCode;
            branchCode = d.branchCode;
            companyName = d.companyName;
            add1 = d.add1;
            add2 = d.add2;
            db = d.db;
        } else {
            showToast(response.message || "Failed to load global values.", { type: "error" });
        }
    } catch (error) {
        console.error("Error loading global values:", error);
        showToast("An error occurred while loading global values.", { type: "error" });
    }
}
function DOrderReport() {

    var reportName = "ORDER_1";
    var vType = "SORD";
    var VNO = ($("#NumDocNo").val() || "").trim();

    var formula =
        "{ORDER1.COMP_CODE} = " + compCode +
        " AND {ORDER1.BRANCH_CODE} = " + branchCode +
        " AND {ORDER1.YEAR_CODE} = " + yearCode +
        " AND {ORDER1.V_TYPE} = '" + vType + "'" +
        " AND {ORDER1.V_NO} = " + VNO;

    console.log("formula: ", formula);

    var formulaFields = {
        Reportname: reportName,
        selectionFormula: formula,
        Database: db,

        Parameters: {
            comp_name: companyName,
            comp_add1: add1,
            comp_add2: add2,
            RPTNAME: "Sales Order",
        }
    };

    console.log("formulaFields: ", formulaFields);
    // Generate timestamp
    var now = new Date();

    var day = String(now.getDate()).padStart(2, '0');
    var month = String(now.getMonth() + 1).padStart(2, '0');
    var year = String(now.getFullYear()).slice(-2);

    var hours = String(now.getHours()).padStart(2, '0');
    var minutes = String(now.getMinutes()).padStart(2, '0');
    var seconds = String(now.getSeconds()).padStart(2, '0');

    var timestamp = `${day}${month}${year}_${hours}${minutes}${seconds}`;

    $.ajax({
        url: 'http://localhost:34088/Report/PendingQCReport',
        type: 'POST',
        data: JSON.stringify(formulaFields),
        contentType: "application/json",
        xhrFields: { responseType: 'blob' },

        success: function (response) {
            console.log("PDF response:", response);
            var file = new Blob([response], { type: 'application/pdf' });

            var fileName = `${reportName}_${timestamp}.pdf`;
            var link = document.createElement('a');
            link.href = URL.createObjectURL(file);
            link.download = fileName;
            document.body.appendChild(link);
            link.click();
            document.body.removeChild(link);
            URL.revokeObjectURL(link.href);
        },

        error: function (xhr, status, error) {
            console.error("Error generating report:", error);
            console.error("Response:", xhr.responseText);
        }
    });
}
