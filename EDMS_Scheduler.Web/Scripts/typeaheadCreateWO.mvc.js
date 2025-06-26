$(document).ready($(function () {

    function autocompletewrapper(obj) {
        var autos = new Bloodhound({
            datumTokenizer: function (datum) {
                return Bloodhound.tokenizers.whitespace(datum.value);
            },
            queryTokenizer: Bloodhound.tokenizers.whitespace,
            remote: {
                wildcard: "%QUERY",
                url: $(obj).data("autocomplete-url") + "?query=%QUERY",
                filter: function (autos) {
                    // Map the remote source JSON array to a JavaScript object array
                    return $.map(autos, function (auto) {

                        return {
                            value: auto.Name,
                            id: auto.Id
                        };
                    });
                }
            },
            limit: 1000
        });

        autos.initialize();

        $(obj).typeahead(
        {
            highlight: true,
            minLength: 0, hint: true,

        },
            {
                name: 'autos',
                displayKey: 'value',
                source: autos.ttAdapter()
            }, {
                templates: {
                    suggestion:function (data) {
                        return '<p>' + data.Text + '</p>';
                    }
                }
            }
        ).on('typeahead:selected', function (obj, datum) {
            onselected(obj, datum);
        });
        //suggestion: Handlebars.compile('<div><strong>{{value}}</strong> – {{year}}</div>')
        if ($(obj).hasClass("focus")) {
            $(obj).focus();
        }

    };

    function onselected(obj, datum) {
        if (!obj || !obj.target || !datum) return;
        $('#' + jQuery(obj.target).data("autocomplete-id-field")).val(datum.id.toString());
    }

    $('*[data-autocomplete-url]')
            .each(function () {
                autocompletewrapper($(this));
            });
})
)