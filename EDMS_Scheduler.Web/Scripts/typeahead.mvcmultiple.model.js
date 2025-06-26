$(document).ready($(function () {

    function autocompletewrapper(obj) {
        var that = this;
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
                        if ($("#IdCustomer").val().length > 0) {
                            if (auto.IdTemp == $("#IdCustomer").val().replace(";", "")) {
                                return {
                                    value: auto.Name,
                                    id: auto.Id
                                };
                            }
                        } else {
                            return {
                                value: auto.Name,
                                id: auto.Id
                            };
                        }

                    });
                }
            },
            limit: 1000
        });

        autos.initialize();

        //$(obj).typeahead({ highlight: true, minLength: 0, hint: true }, {
        //    name: 'autos', displayKey: 'value', source: autos.ttAdapter()
        //}).on('typeahead:selected', function (obj, datum) {
        //    onselected(obj, datum);
        //    $("#" + $(obj)[0].currentTarget.id).val("");
        //});


        $(obj).typeahead({ highlight: true, minLength: 3, hint: true }, {
            name: 'autos',
            displayKey: 'value',
            source: autos
        }).on('typeahead:select', function(obj, datum) {
            onselected(obj, datum);
            $("#" + $(obj)[0].currentTarget.id).val("");
        });

        if ($(obj).hasClass("focus")) {
            $(obj).focus();
        }

    };

    function onselected(obj, datum) {
        var area = $("#divbadgepassive");
        var element = "";
        if (!obj || !obj.target || !datum) return;
        var appo = $('#' + jQuery(obj.target).data("autocomplete-id-field")).val().length > 0 ? $('#' + jQuery(obj.target).data("autocomplete-id-field")).val() + ";" : $('#' + jQuery(obj.target).data("autocomplete-id-field")).val();
        if (datum.value.toString().indexOf("(Soc:") > 0) {
            $("#Isresource").val("true");
        } else {
            $("#Isresource").val("false");
            area = $("#divbadgeactive");
            element = "<div class=\"col-md-12\" id='span_" + datum.id.toString() + "' ><div class=\"col-md-6\" >" +
            "<span class='tag label label-info'><span>" + datum.value.toString() + "</span>" +
            "<a id='elem_" + datum.id.toString() + "' onclick=\"javascript:removespan('" + datum.id.toString() + "')\">" +
            "<i class='glyphicon glyphicon-remove-circle' style='color:#FFFFFF;z-index:999'></i></a></span></div>" +
            "<div class=\"col-md-6 text-left\" id=\"partialamountsection\"><input type=\"text\" placeholder=\"Partial Amount\"  class=\"form-control decimal-2-places\" id=\"amount_" + datum.id.toString() + "\"/></div></div>";
        }
        if (jQuery(obj.target).data("autocomplete-id-field").indexOf("Vendor") >= 0) {
            area = $("#divbadgepassive");
            element = "<div class=\"col-md-12\" id='span_" + datum.id.toString() + "' ><div class=\"col-md-6\" >" +
            "<span class='tag label label-info'><span>" + datum.value.toString() + "</span>" +
            "<a id='elem_" + datum.id.toString() + "' onclick=\"javascript:removespan('" + datum.id.toString() + "')\">" +
            "<i class='glyphicon glyphicon-remove-circle' style='color:#FFFFFF;z-index:999'></i></a></span></div></div>";
        }
        // if (jQuery(obj.target).data("autocomplete-id-field").indexOf("VMProjectP") >= 0) {
        if (jQuery(obj.target)[0].id == "VMProjectP") {
            area = $("#divbadgeprjs");
            element = "<br/><div class=\"col-md-12 text-left\" style=\"padding-left:0px;\" id='span_" + datum.id.toString() + "' ><div class=\"col-md-6\" style=\"padding-left:0px;\">" +
          "<span class='tag label label-info'><span>" + datum.value.toString() + "</span>" +
          "<a id='elem_" + datum.id.toString() + "' onclick=\"javascript:removespan('" + datum.id.toString() + "')\">" +
          "<i class='glyphicon glyphicon-remove-circle' style='color:#FFFFFF;z-index:999'></i></a></span></div>" +
          "<div class=\"col-md-6\"><div class=\"col-md-12\">" +
          "<div class=\"col-md-3 text-left\" ><select  class=\"form-control \" id=\"UoMPrjs_" + datum.id.toString() + "\"><option value=\"0\" selected>Select UoM</option>" +
          "<option value=\"1\" >Episode</option>" +
          "<option value=\"2\" >Hours</option>" +
          "<option value=\"3\" >Minutes</option>" +
            "</select></div>" +
          "<div class=\"col-md-3 text-left\" ><input type=\"text\" placeholder=\"Qty\"  class=\"form-control \" id=\"projectqty_" + datum.id.toString() + "\"/></div>" +
          "<div class=\"col-md-3 text-left\" ><input type=\"text\" placeholder=\"Unit Cost\"  class=\"form-control moltiplicatore\" id=\"projectunitcost_" + datum.id.toString() + "\"/></div>" +
          "<div class=\"col-md-3 text-left\" ><input type=\"text\" readonly=\"readonly\" placeholder=\"Partial Amount\"  class=\"form-control decimal-2-places\" id=\"projectamount_" + datum.id.toString() + "\"/></div>" +
           "</div></div>" +
            "</div>";

        }
        //
        //alert($(obj.target).id);
        $('#' + jQuery(obj.target).data("autocomplete-id-field")).val(appo + datum.id.toString()).change();
        if (jQuery(obj.target).data("autocomplete-id-field").indexOf("Customer") >= 0) {
            $("#prjsection").show();
            return;
        }
        if (obj.target.id == "VMProject") {
            // filterprj();
        }




        $(area).append(element);
        if (jQuery(obj.target).data("autocomplete-id-field").indexOf("Vendor") >= 0) {
            fillresources(datum.id.toString());
        }
    }
    function removespan(id) {
        $("#span_" + id).remove();
    }


    $('*[data-autocomplete-url]')
            .each(function () {
                autocompletewrapper($(this));
            });
})
)