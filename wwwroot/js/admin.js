(function () {
    const sidebar = document.getElementById('sidebar');
    const toggle = document.getElementById('sidebarToggle');
    const backdrop = document.getElementById('sidebarBackdrop');

    if (toggle && sidebar && backdrop) {
        toggle.addEventListener('click', function () {
            sidebar.classList.toggle('open');
            backdrop.classList.toggle('show');
        });

        backdrop.addEventListener('click', function () {
            sidebar.classList.remove('open');
            backdrop.classList.remove('show');
        });
    }
})();

$(document).ready(function () {

    $('.datatable').each(function () {

        var defaultOrderColumn = $(this).data('order-column');
        var defaultOrderDirection = $(this).data('order-direction');

        var tableOptions = {
            responsive: true,
            autoWidth: false,
            pageLength: 10,
            lengthMenu: [10, 25, 50, 100],
            ordering: true,
            searching: true,
            paging: true,
            info: true,
            dom:
                "<'row align-items-center mb-3'<'col-md-6'l><'col-md-6'f>>" +
                "<'row'<'col-12'tr>>" +
                "<'row align-items-center mt-3'<'col-md-6'i><'col-md-6'p>>",
            language: {
                search: "",
                searchPlaceholder: "Search records...",
                lengthMenu: "Show _MENU_ entries",
                info: "Showing _START_ to _END_ of _TOTAL_ entries",
                emptyTable: "No data available",
                zeroRecords: "No matching records found"
            }
        };

        if (defaultOrderColumn !== undefined && defaultOrderDirection !== undefined) {
            tableOptions.order = [[parseInt(defaultOrderColumn), defaultOrderDirection]];
        }

        $(this).DataTable(tableOptions);
    });

});