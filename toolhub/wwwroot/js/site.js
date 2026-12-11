// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
$(document).ready(function () {
    let searchTimer;

    $(document).on("input", "[data-search-url]", function () {
        const $input =$(this);
        const url = $input.data("search-url");
        const target = $input.data("search-target");
        const term = $input.val();

        clearTimeout(searchTimer);
        searchTimer = setTimeout(function () {
            $.get(url, { term: term }, function (html) {
                $(target).html(html);
            });
        }, 250);
    });
});