// Kendi sitemize giden AJAX POST isteklerine CSRF token ekler (dış sitelere gönderilmez)
$.ajaxPrefilter(function (options, originalOptions, jqXHR) {
    if (!options.crossDomain && options.type.toUpperCase() !== 'GET') {
        jqXHR.setRequestHeader('RequestVerificationToken', $('meta[name="csrf-token"]').attr('content'));
    }
});
