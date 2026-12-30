// Kendi sitemize giden AJAX POST isteklerine CSRF token ekler (dış sitelere gönderilmez)
$.ajaxPrefilter(function (options, originalOptions, jqXHR) {
    if (!options.crossDomain && options.type.toUpperCase() !== 'GET') {
        jqXHR.setRequestHeader('RequestVerificationToken', $('meta[name="csrf-token"]').attr('content'));
    }
});

// Favori kalbi
$(document).on('click', 'button[data-favorite]', function () {
    const button = $(this).prop('disabled', true);
    $.post('/Favorite/Toggle/' + button.data('favorite'))
        .done(function (res) {
            button.attr('aria-pressed', res.favorite);
            button.find('i').toggleClass('fa-solid', res.favorite).toggleClass('fa-regular', !res.favorite);
        })
        .always(() => button.prop('disabled', false));
});
