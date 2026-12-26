using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace CatCursor
{
    public partial class App : Application
    {
        private const int ATTACH_PARENT_PROCESS = -1;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        public App()
        {
            AttachConsole(ATTACH_PARENT_PROCESS);
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            string message = "Unhandled exception: " + e.ExceptionObject;
            Console.WriteLine(message);
            MessageBox.Show(message, "CatCursor error");
        }

        private static void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            string message = "Unhandled UI exception: " + e.Exception;
            Console.WriteLine(message);
            MessageBox.Show(message, "CatCursor error");
        }
    }
}
