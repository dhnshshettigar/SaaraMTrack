$(document).ready(function () {

    const sidebar = $('.sidebar');
    const toggleBtn = $('#sidebarToggle');

    // Disable transitions during initial state restore
    sidebar.addClass('no-transition');

    // Load sidebar state
    if (localStorage.getItem('sidebar-collapsed') === 'true') {
        sidebar.addClass('collapsed');
    }

    // Re-enable transitions after state is applied
    requestAnimationFrame(function () {
        sidebar.removeClass('no-transition');
    });

    // Toggle sidebar
    toggleBtn.on('click', function () {
        sidebar.toggleClass('collapsed');
        localStorage.setItem(
            'sidebar-collapsed',
            sidebar.hasClass('collapsed')
        );
    });

    // Mobile Sidebar Toggle
    const mobileToggle = $('#mobileMenuToggle');
    const overlay = $('#sidebarOverlay');

    mobileToggle.on('click', function () {
        sidebar.addClass('mobile-open');
        overlay.addClass('show');
        $('body').css('overflow', 'hidden'); // Prevent background scrolling
    });

    overlay.on('click', function () {
        sidebar.removeClass('mobile-open');
        overlay.removeClass('show');
        $('body').css('overflow', '');
    });

    // ACTIVE MENU DETECTION (controller-based)
    var pathParts = window.location.pathname.toLowerCase().split('/');
    var controller = pathParts.length > 1 ? pathParts[1] : '';

    $('.menu a').each(function () {
        var href = $(this).attr('href').toLowerCase();
        if (href.includes('/' + controller + '/')) {
            $(this).closest('li').addClass('active');
        }
    });

    $(document).on('click', '.action-menu-toggle', function (e) {
        e.stopPropagation();
        var menu = $(this).closest('.action-menu');
        $('.action-menu').not(menu).removeClass('open open-up fixed');
        menu.toggleClass('open');

        if (menu.hasClass('open')) {
            var items = menu.find('.action-menu-items');
            var btnRect = this.getBoundingClientRect();

            items.css({ display: 'block' });
            var menuRect = items[0].getBoundingClientRect();

            var left = btnRect.right - menuRect.width;
            var top = btnRect.bottom + 6;

            if (top + menuRect.height > window.innerHeight) {
                top = btnRect.top - menuRect.height - 6;
            }

            if (left < 8) {
                left = 8;
            }

            items.css({
                top: top + 'px',
                left: left + 'px'
            });
            menu.addClass('fixed');
        }
    });

    $(document).on('click', function () {
        $('.action-menu').removeClass('open open-up fixed');
        $('.action-menu-items').removeAttr('style');
    });

    $(document).on('click', '.lead-toggle', function (e) {
        e.preventDefault();
        e.stopPropagation();
        var id = $(this).data('leadId');
        var row = $('.lead-details-row[data-lead-id="' + id + '"]');
        row.toggleClass('open');
    });

    // Quick add Area from Lead forms
    $(document).on('click', '#quickAreaSave', function () {
        var name = $('#quickAreaName').val();
        var pin = $('#quickAreaPin').val();
        var error = $('#quickAreaError');

        error.hide();

        $.post('/Area/QuickCreate', { areaName: name, pinCode: pin })
            .done(function (res) {
                if (res && res.success) {
                    var option = new Option(res.name, res.id, true, true);
                    $('#AreaId').append(option).trigger('change');
                    $('#quickAddAreaModal').modal('hide');
                    $('#quickAreaName').val('');
                    $('#quickAreaPin').val('');
                } else {
                    error.text(res && res.message ? res.message : 'Unable to add area.').show();
                }
            })
            .fail(function () {
                error.text('Unable to add area.').show();
            });
    });
});

// Toggle password visibility
$(document).on('click', '.password-toggle', function () {
    var input = $(this).siblings('input');
    if (!input.length) return;
    var type = input.attr('type') === 'password' ? 'text' : 'password';
    input.attr('type', type);
});

// Floating labels for select fields
$('.floating-field select').each(function () {
    var field = $(this).closest('.floating-field');
    if ($(this).val()) {
        field.addClass('has-value');
    }
});

$(document).on('change', '.floating-field select', function () {
    var field = $(this).closest('.floating-field');
    if ($(this).val()) {
        field.addClass('has-value');
    } else {
        field.removeClass('has-value');
    }
});

    // Recalculate totals on discount change (only when editable)
    $(document).on('input', '.discount-percent', function () {
        if ($(this).is('[readonly]')) return;

        var container = $(this).closest('form');
        if (container.length === 0) return;

        var basePrice = parseFloat(container.find('.product-price').val()) || 0;
        var discountPercent = parseFloat(container.find('.discount-percent').val()) || 0;
        if (discountPercent < 0) discountPercent = 0;
        if (discountPercent > 100) discountPercent = 100;

        var taxableBase = basePrice * (1 - (discountPercent / 100));

        var taxMode = container.find('input[name="TaxMode"]').val();
        var cgst = 0, sgst = 0, igst = 0;

        if (taxMode === 'igst')
        {
            igst = taxableBase * 0.18;
        }
        else
        {
            cgst = taxableBase * 0.09;
            sgst = taxableBase * 0.09;
        }

        var totalTax = cgst + sgst + igst;
        var totalPayable = taxableBase + totalTax;

        container.find('.cgst-amount').val(cgst.toFixed(2));
        container.find('.sgst-amount').val(sgst.toFixed(2));
        container.find('.igst-amount').val(igst.toFixed(2));
        container.find('.total-payable').val(totalPayable.toFixed(2));

        var totalPaid = parseFloat(container.find('input[name="TotalPaid"]').val()) || 0;
        var remaining = totalPayable - totalPaid;
        var remainingLabel = container.find('.remaining-balance');
        if (remainingLabel.length) {
            remainingLabel.text(remaining.toFixed(2));
        }
    });


// Blur background when reset password modal is open
var resetModal = document.getElementById('resetPasswordModal');
if (resetModal) {
    resetModal.addEventListener('show.bs.modal', function () {
        document.querySelector('.main-content')?.classList.add('modal-blur');
        document.querySelector('.sidebar')?.classList.add('modal-blur');
    });
    resetModal.addEventListener('hidden.bs.modal', function () {
        document.querySelector('.main-content')?.classList.remove('modal-blur');
        document.querySelector('.sidebar')?.classList.remove('modal-blur');
    });
}

// Blur background when profile modal is open
var profileModal = document.getElementById('profileModal');
if (profileModal) {
    profileModal.addEventListener('show.bs.modal', function () {
        document.querySelector('.main-content')?.classList.add('modal-blur');
        document.querySelector('.sidebar')?.classList.add('modal-blur');
    });
    profileModal.addEventListener('hidden.bs.modal', function () {
        document.querySelector('.main-content')?.classList.remove('modal-blur');
        document.querySelector('.sidebar')?.classList.remove('modal-blur');
    });
}

// Blur background when settings modal is open
var settingsModal = document.getElementById('settingsModal');
if (settingsModal) {
    settingsModal.addEventListener('show.bs.modal', function () {
        document.querySelector('.main-content')?.classList.add('modal-blur');
        document.querySelector('.sidebar')?.classList.add('modal-blur');
    });
    settingsModal.addEventListener('hidden.bs.modal', function () {
        document.querySelector('.main-content')?.classList.remove('modal-blur');
        document.querySelector('.sidebar')?.classList.remove('modal-blur');
    });
}

// Profile dropdown toggle
$(document).ready(function () {
    var profileToggle = $('#profileDropdownToggle');
    var profileMenu = $('#profileDropdownMenu');

    profileToggle.on('click', function (e) {
        e.stopPropagation();
        profileMenu.toggleClass('show');
    });

    $(document).on('click', function (e) {
        if (!$(e.target).closest('.profile-dropdown').length) {
            profileMenu.removeClass('show');
        }
    });

    profileMenu.on('click', function (e) {
        e.stopPropagation();
    });

    // Clear alerts automatically when any modal is hidden
    // so they do not persist the next time the modal is opened manually
    $('.modal').on('hidden.bs.modal', function () {
        $(this).find('.alert').remove();
    });
});

