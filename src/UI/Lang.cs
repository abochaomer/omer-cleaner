using System.Collections.Generic;

namespace OmerCleaner
{
    internal static class Lang
    {
        public static bool IsArabic = true;

        public static void Load() { IsArabic = Settings.Get("lang", "ar") != "en"; }

        public static void Set(bool arabic)
        {
            IsArabic = arabic;
            Settings.Set("lang", arabic ? "ar" : "en");
        }

        public static string T(string key)
        {
            string[] v;
            if (Map.TryGetValue(key, out v)) return IsArabic ? v[0] : v[1];
            return key;
        }

        public static string F(string key, params object[] args) { return string.Format(T(key), args); }

        private static readonly Dictionary<string, string[]> Map = new Dictionary<string, string[]>
        {
            // app & navigation
            { "app.name", new[] { "عمر كلينر", "Omer Cleaner" } },
            { "app.tagline", new[] { "نظافة وسرعة لجهازك", "Keep your PC clean & fast" } },
            { "nav.home", new[] { "الرئيسية", "Dashboard" } },
            { "nav.cleaner", new[] { "التنظيف", "Cleaner" } },
            { "nav.startup", new[] { "بداية التشغيل", "Startup" } },
            { "nav.analyzer", new[] { "محلل المساحة", "Disk Analyzer" } },
            { "nav.uninstall", new[] { "البرامج المثبتة", "Uninstaller" } },
            { "nav.settings", new[] { "الإعدادات", "Settings" } },
            { "lang.switch", new[] { "English", "العربية" } },
            { "admin.on", new[] { "وضع المدير مفعّل", "Administrator mode" } },
            { "admin.off", new[] { "وضع المستخدم العادي", "Standard user mode" } },
            { "admin.restart", new[] { "إعادة التشغيل كمدير", "Restart as administrator" } },
            { "admin.needed", new[] { "بعض العناصر محتاجة صلاحيات المدير عشان تتنظّف.", "Some items need administrator rights to be cleaned." } },
            { "common.ok", new[] { "حسناً", "OK" } },
            { "common.cancel", new[] { "إلغاء", "Cancel" } },
            { "common.refresh", new[] { "تحديث", "Refresh" } },
            { "common.open", new[] { "فتح المكان", "Open location" } },
            { "common.busy", new[] { "انتظر لحدي ما العملية الحالية تخلص.", "Please wait for the current operation to finish." } },

            // home
            { "home.title", new[] { "لوحة التحكم", "Dashboard" } },
            { "home.subtitle", new[] { "نظرة سريعة على حالة جهازك", "A quick look at your PC's health" } },
            { "home.hero.title", new[] { "جهازك محتاج شوية نظافة؟", "Does your PC need a tidy-up?" } },
            { "home.hero.text", new[] { "افحص الملفات المؤقتة والكاش وبقايا التحديثات، وشوف كم المساحة الممكن ترجعها.", "Scan temporary files, caches and update leftovers to see how much space you can reclaim." } },
            { "home.hero.button", new[] { "فحص سريع", "Quick scan" } },
            { "home.lastclean", new[] { "آخر تنظيف: {0}", "Last clean: {0}" } },
            { "home.never", new[] { "ما اتعمل لسه", "never" } },
            { "home.totalfreed", new[] { "إجمالي المساحة المحررة: {0}", "Total space freed: {0}" } },
            { "home.ram", new[] { "الذاكرة", "Memory" } },
            { "home.disk", new[] { "قرص النظام", "System drive" } },
            { "home.system", new[] { "النظام", "System" } },
            { "home.used", new[] { "مستخدم", "used" } },
            { "home.of", new[] { "{0} من {1}", "{0} of {1}" } },
            { "home.free", new[] { "{0} فاضية", "{0} free" } },
            { "home.startup.title", new[] { "بداية التشغيل", "Startup apps" } },
            { "home.startup.text", new[] { "{0} برنامج بيفتح مع الويندوز", "{0} apps launch with Windows" } },
            { "home.apps.title", new[] { "البرامج المثبتة", "Installed programs" } },
            { "home.apps.text", new[] { "{0} برنامج مثبت", "{0} programs installed" } },
            { "home.disk.title", new[] { "محلل المساحة", "Disk analyzer" } },
            { "home.disk.text", new[] { "اعرف ياتو فولدر واكل الهارد", "Find what's eating your disk" } },
            { "home.manage", new[] { "إدارة", "Manage" } },
            { "home.loading", new[] { "جاري التحميل...", "Loading..." } },

            // cleaner
            { "clean.title", new[] { "التنظيف", "Cleaner" } },
            { "clean.subtitle", new[] { "امسح الملفات المؤقتة والكاش بأمان", "Safely remove temporary files and caches" } },
            { "clean.scan", new[] { "فحص", "Analyze" } },
            { "clean.clean", new[] { "تنظيف", "Clean" } },
            { "clean.stop", new[] { "إيقاف", "Stop" } },
            { "clean.idle", new[] { "اضغط فحص عشان تعرف المساحة الممكن ترجعها", "Click Analyze to find out how much space you can reclaim" } },
            { "clean.scanning", new[] { "جاري الفحص: {0}", "Analyzing: {0}" } },
            { "clean.cleaning", new[] { "جاري التنظيف: {0}", "Cleaning: {0}" } },
            { "clean.found", new[] { "ممكن توفّر {0}", "{0} can be freed" } },
            { "clean.foundsub", new[] { "{0} ملف في {1} عنصر محدد", "{0} files in {1} selected items" } },
            { "clean.done", new[] { "تم تحرير {0}", "{0} freed" } },
            { "clean.donesub", new[] { "اتمسح {0} ملف، واتخطّى {1} ملف مستخدم حالياً", "{0} files deleted, {1} files in use were skipped" } },
            { "clean.confirm.title", new[] { "تأكيد التنظيف", "Confirm cleaning" } },
            { "clean.confirm.text", new[] { "حيتم حذف {0} من العناصر المحددة. الملفات دي مؤقتة وبتتولد تاني براها. نواصل؟", "{0} will be deleted from the selected items. These are temporary files that get recreated as needed. Continue?" } },
            { "clean.nothing", new[] { "ما في حاجة محددة للتنظيف.", "Nothing selected to clean." } },
            { "clean.group.windows", new[] { "ويندوز", "Windows" } },
            { "clean.group.browsers", new[] { "المتصفحات", "Browsers" } },
            { "clean.group.system", new[] { "النظام", "System" } },
            { "clean.note.admin", new[] { "يحتاج صلاحيات المدير", "Requires administrator" } },
            { "clean.note.running", new[] { "المتصفح شغال، بعض الملفات ممكن تتخطى", "Browser is running; some files may be skipped" } },
            { "clean.note.notscanned", new[] { "—", "—" } },
            { "clean.files", new[] { "{0} ملف", "{0} files" } },
            { "clean.selectall", new[] { "تحديد الكل", "Select all" } },
            { "clean.selectnone", new[] { "إلغاء التحديد", "Select none" } },

            { "item.usertemp", new[] { "الملفات المؤقتة للمستخدم", "User temporary files" } },
            { "item.wintemp", new[] { "ملفات ويندوز المؤقتة", "Windows temporary files" } },
            { "item.recycle", new[] { "سلة المحذوفات", "Recycle Bin" } },
            { "item.thumbs", new[] { "كاش الصور المصغّرة", "Thumbnail cache" } },
            { "item.crash", new[] { "ملفات الأعطال وتقاريرها", "Crash dumps & reports" } },
            { "item.wer", new[] { "أرشيف تقارير أخطاء ويندوز", "Windows error report archive" } },
            { "item.wupdate", new[] { "بقايا تحديثات ويندوز", "Windows Update leftovers" } },
            { "item.delivery", new[] { "كاش تحسين التوصيل", "Delivery Optimization cache" } },
            { "item.chrome", new[] { "كاش جوجل كروم", "Google Chrome cache" } },
            { "item.edge", new[] { "كاش مايكروسوفت إيدج", "Microsoft Edge cache" } },
            { "item.brave", new[] { "كاش بريف", "Brave cache" } },
            { "item.opera", new[] { "كاش أوبرا", "Opera cache" } },
            { "item.firefox", new[] { "كاش فايرفوكس", "Firefox cache" } },

            // startup
            { "startup.title", new[] { "بداية التشغيل", "Startup apps" } },
            { "startup.subtitle", new[] { "اختار البرامج البتفتح مع الويندوز عشان الإقلاع يبقى أسرع", "Choose which apps launch with Windows for a faster boot" } },
            { "startup.summary", new[] { "{0} مفعّل من أصل {1}", "{0} of {1} enabled" } },
            { "startup.empty", new[] { "ما في برامج في بداية التشغيل", "No startup apps found" } },
            { "startup.enabled", new[] { "مفعّل", "Enabled" } },
            { "startup.disabled", new[] { "معطّل", "Disabled" } },
            { "startup.src.userrun", new[] { "المستخدم الحالي", "Current user" } },
            { "startup.src.machinerun", new[] { "كل المستخدمين", "All users" } },
            { "startup.src.userfolder", new[] { "فولدر بداية التشغيل", "Startup folder" } },
            { "startup.src.commonfolder", new[] { "فولدر بداية التشغيل العام", "Common startup folder" } },
            { "startup.needadmin", new[] { "تعديل العنصر ده محتاج صلاحيات المدير.", "Changing this item requires administrator rights." } },
            { "startup.failed", new[] { "ما قدرنا نعدّل العنصر ده.", "Could not change this item." } },
            { "startup.note", new[] { "التعطيل هنا آمن وبتقدر ترجعه في أي وقت، ونفس طريقة مدير المهام.", "Disabling here is safe and reversible — it works exactly like Task Manager." } },

            // analyzer
            { "an.title", new[] { "محلل المساحة", "Disk Analyzer" } },
            { "an.subtitle", new[] { "اعرف المساحة ماشة وين بالضبط", "See exactly where your space goes" } },
            { "an.choose", new[] { "اختار قرص عشان تحلله", "Choose a drive to analyze" } },
            { "an.folder", new[] { "اختيار فولدر", "Choose folder" } },
            { "an.drive.free", new[] { "{0} فاضية من {1}", "{0} free of {1}" } },
            { "an.scanning", new[] { "جاري التحليل...", "Analyzing..." } },
            { "an.progress", new[] { "{0} ملف · {1}", "{0} files · {1}" } },
            { "an.folders", new[] { "الفولدرات", "Folders" } },
            { "an.bigfiles", new[] { "أكبر الملفات", "Largest files" } },
            { "an.files.here", new[] { "ملفات في الفولدر ده ({0})", "Files in this folder ({0})" } },
            { "an.items", new[] { "{0} ملف", "{0} files" } },
            { "an.new", new[] { "تحليل جديد", "New analysis" } },
            { "an.empty", new[] { "الفولدر ده فاضي", "This folder is empty" } },
            { "an.cancelled", new[] { "اتوقف التحليل", "Analysis cancelled" } },

            // uninstall
            { "un.title", new[] { "البرامج المثبتة", "Uninstaller" } },
            { "un.subtitle", new[] { "شيل البرامج الما محتاجها وارجع مساحتك", "Remove programs you no longer need" } },
            { "un.search", new[] { "ابحث عن برنامج...", "Search programs..." } },
            { "un.count", new[] { "{0} برنامج", "{0} programs" } },
            { "un.uninstall", new[] { "إلغاء التثبيت", "Uninstall" } },
            { "un.col.name", new[] { "الاسم", "Name" } },
            { "un.col.size", new[] { "الحجم", "Size" } },
            { "un.col.date", new[] { "تاريخ التثبيت", "Installed" } },
            { "un.confirm.title", new[] { "إلغاء تثبيت برنامج", "Uninstall program" } },
            { "un.confirm.text", new[] { "حيتم تشغيل برنامج إلغاء التثبيت الخاص بـ \"{0}\". نواصل؟", "The uninstaller for \"{0}\" will be launched. Continue?" } },
            { "un.failed", new[] { "ما قدرنا نشغّل برنامج إلغاء التثبيت.", "Could not launch the uninstaller." } },
            { "un.empty", new[] { "ما لقينا برامج مطابقة", "No matching programs" } },
            { "un.unknown", new[] { "غير معروف", "Unknown" } },

            // settings
            { "set.title", new[] { "الإعدادات", "Settings" } },
            { "set.subtitle", new[] { "خصّص البرنامج على كيفك", "Make it yours" } },
            { "set.lang", new[] { "اللغة", "Language" } },
            { "set.lang.text", new[] { "الواجهة بتتقلب يمين ويسار حسب اللغة.", "The layout mirrors automatically for each language." } },
            { "set.admin", new[] { "الصلاحيات", "Permissions" } },
            { "set.admin.text", new[] { "وضع المدير بيخليك تنظّف ملفات النظام وتعدّل برامج بداية التشغيل لكل المستخدمين.", "Administrator mode lets you clean system files and manage startup apps for all users." } },
            { "set.about", new[] { "عن البرنامج", "About" } },
            { "set.about.text", new[] { "الإصدار 1.0 · تطوير عمر عثمان", "Version 1.0 · Developed by Omer Osman" } },
            { "set.about.safe", new[] { "البرنامج ما بيلمس الريجستري ولا ملفاتك الشخصية، وكل حذف بيكون بعد موافقتك.", "Never touches the registry or your personal files — nothing is deleted without your approval." } },
        };
    }
}
