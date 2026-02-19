using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CarRentalSystem;

namespace Car_Rental_System__Finals_
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 1. Initialize your existing classes
            FileHandler fh = new FileHandler();
            RentalManager rm = new RentalManager(fh);
            MaintenanceManager mm = new MaintenanceManager(fh);

            // 2. Initialize the Web Server and pass the tools to it
            WebAPIServer webServer = new WebAPIServer(fh, rm, mm);

            // 3. Start the server
            webServer.Start();

            // 4. Keep the console app open so the server stays alive
            Console.WriteLine("Server is running. Press Enter to stop.");
            Console.ReadLine();


        }
    }
}