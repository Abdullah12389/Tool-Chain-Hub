$(document).ready(function () {
    let searchTimer;

    $(document).on("input", "[data-search-url]", function () {
        const $input = $(this);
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

    $(document).on("click", "[data-page-url]", function () {
        const $btn = $(this);
        if ($btn.prop("disabled")) return;

        const url = $btn.data("page-url");
        const target = $btn.data("page-target");

        $.get(url, function (html) {
            $(target).html(html);
            window.scrollTo({ top: 0, behavior: "smooth" });
        });
    });
});
