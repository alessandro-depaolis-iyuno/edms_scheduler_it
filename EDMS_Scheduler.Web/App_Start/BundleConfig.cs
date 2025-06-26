using System.Web;
using System.Web.Optimization;

namespace EDMS_Scheduler.Web
{
    public class BundleConfig
    {
        // Per ulteriori informazioni sul Bundling, visitare il sito Web all'indirizzo http://go.microsoft.com/fwlink/?LinkId=254725
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(
                        "~/Scripts/jquery-{version}.js"));
            bundles.Add(new ScriptBundle("~/bundles/underscore").Include(
                   "~/Scripts/underscore.js"));
            bundles.Add(new ScriptBundle("~/bundles/jqueryui").Include(
                        "~/Scripts/jquery-ui.js",
                        "~/Scripts/i18n/jquery.ui.datepicker-it.js"
                        ));

            bundles.Add(new ScriptBundle("~/bundles/jqueryval").Include(
                        "~/Scripts/jquery.unobtrusive*",
                        "~/Scripts/jquery.validate*"));

            //bundles.Add(new ScriptBundle("~/bundles/daypilot").Include(
            //            "~/Scripts/DayPilot/daypilot-all.min.js"));

            bundles.Add(new ScriptBundle("~/bundles/printarea").Include(
                        "~/Scripts/jquery.PrintArea.js"));

            // Utilizzare la versione di sviluppo di Modernizr per eseguire attività di sviluppo e formazione. Successivamente, quando si è
            // pronti per passare alla produzione, utilizzare lo strumento di compilazione disponibile all'indirizzo http://modernizr.com per selezionare solo i test necessari.
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                        "~/Scripts/modernizr-*"));
            bundles.Add(new ScriptBundle("~/bundles/bootstrap").Include(
                        "~/Scripts/bootstrap*"));

            bundles.Add(new ScriptBundle("~/bundles/grid").Include(
                      "~/Scripts/gridmvc.js", "~/Scripts/gridmin.js"));
            bundles.Add(new ScriptBundle("~/bundles/datetime").Include(
              //  "~/Scripts/DateTime/jquery.datetimepicker.js",
               "~/Scripts/DateTime/jquery-ui.multidatespicker.js"
                ));


            bundles.Add(new ScriptBundle("~/bundles/toastr").Include("~/Scripts/toastr.js"));

            //bundles.Add(new StyleBundle("~/Content/css").Include("~/Content/site.css", "~/Content/menu.css"));
            bundles.Add(new StyleBundle("~/Content/css").Include("~/Content/site.css"));

            bundles.Add(new StyleBundle("~/Content/datetime").Include("~/Content/jquery.datetimepicker.css"));
            bundles.Add(new StyleBundle("~/Content/bootstrap").Include("~/Content/bootstrap.css"));
            
            bundles.Add(new StyleBundle("~/Content/themes/base/css").Include(
                        "~/Content/themes/base/jquery.ui.core.css",
                        "~/Content/themes/base/jquery.ui.resizable.css",
                        "~/Content/themes/base/jquery.ui.selectable.css",
                        "~/Content/themes/base/jquery.ui.accordion.css",
                        "~/Content/themes/base/jquery.ui.autocomplete.css",
                        "~/Content/themes/base/jquery.ui.button.css",
                        "~/Content/themes/base/jquery.ui.dialog.css",
                        "~/Content/themes/base/jquery.ui.slider.css",
                        "~/Content/themes/base/jquery.ui.tabs.css",
                        "~/Content/themes/base/jquery.ui.datepicker.css",
                        "~/Content/themes/base/jquery.ui.progressbar.css",
                        "~/Content/themes/base/jquery.ui.theme.css")
                        );

            bundles.Add(new StyleBundle("~/Content/daypilot").Include("~/Content/Sheduler_themes/Themes/*.css","~/Content/Sheduler_themes/Media/*.css"));
            bundles.Add(new StyleBundle("~/Content/grid").Include("~/Content/Gridmvc.css"));//,"~/Content/bootstrap.css"));
            bundles.Add(new StyleBundle("~/Content/toastr").Include("~/Content/toastr.css"));

            
        }
    }
}