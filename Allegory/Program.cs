// Example paths:
// C:\Users\jpetsche\Pictures\Fractals
// C:\Users\JoePetsche\Downloads (laptop)
// S:\Pictures\2025_07_06 El Dente and Wilson Peak

using System.Reflection;
using Allegory;
using Allegory.POCOs;

public static class Program
{
    public static int RENAME_SIZE = 3; // other numbers not supported yet

    // TODO: implement intRenameSize(3)
    static void Main(string[] args)
    {
        string folderPath = @"."; // Default to current directory
        string fullPath = Path.GetFullPath(folderPath);
        bool suppressGoodFiles = true;
        bool skipAuditCsvOutput = false;
        bool executeRename = false;
        bool undoRename = false;
        int lineWidth = 80;
        int intRenameSize = 3; // other numbers not supported yet
        
        // Print Version to console
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        Console.WriteLine($"Version: {version}");

        if (args.Any(a => a.Equals("-version", StringComparison.OrdinalIgnoreCase) || a.Equals("--version", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        // Parse arguments
        if (args.Length > 0)
        {
            folderPath = args[0];
            fullPath = Path.GetFullPath(folderPath);

            if (args.Any(a => a.Equals("-noaudit", StringComparison.OrdinalIgnoreCase)))
            {
                skipAuditCsvOutput = true;
            }
            
            // allow go or do or execute
            if (args.Any(a => a.Equals("-go", StringComparison.OrdinalIgnoreCase) || a.Equals("-do", StringComparison.OrdinalIgnoreCase) || a.Equals("-execute", StringComparison.OrdinalIgnoreCase)))
            {
                undoRename = false;
                executeRename = true;
            }
            
            // -undo or -revert 
            if (args.Any(a => a.Equals("-undo", StringComparison.OrdinalIgnoreCase) || a.Equals("-revert", StringComparison.OrdinalIgnoreCase)))
            {
                undoRename = true;
                // incase two parameters are provided, make sure the rename is not executed
                executeRename = false;
            }
        }
        else
        {
            Console.WriteLine("Enter the folder path containing JPEG files (or press Enter for current directory):");
            string? userInput = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(userInput))
            {
                folderPath = userInput;
                fullPath = Path.GetFullPath(folderPath);
            }
            // Ask if audit should be skipped
            Console.WriteLine("Skip audit CSV output? (y/N):");
            string? auditInput = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(auditInput) && auditInput.Trim().ToLower().StartsWith("y"))
            {
                skipAuditCsvOutput = true;
            }
            // Ask for rename execution if not provided in args
            Console.WriteLine("Execute file renaming? (y/N):");
            string? renameInput = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(renameInput) && renameInput.Trim().ToLower().StartsWith("y"))
            {
                executeRename = true;
            }
        }

        // Validate folder path
        if (!Directory.Exists(fullPath))
        {
            Console.WriteLine($"Error: Directory '{fullPath}' does not exist.");
            return;
        }

        // Print the folder being scanned
        Console.WriteLine($"Scanning for image files in: {fullPath}");
        Console.WriteLine("Collecting metadata for author detection and audit (this may take a while)...");
        Console.WriteLine(new string('=', lineWidth));

        // the main scan pass
        var allResults = new List<FileProcessResult>();
        FileManipulation.FindFiles(fullPath, allResults, suppressGoodFiles);

        // Update MOV dates from matching JPEGs
        Console.WriteLine("Checking MOV files for matching JPEGs...");
        FileMOV.UpdateMovDatesFromJpeg(allResults);

        // Find similar files
        Console.WriteLine("Finding similar files releated to each image...");
        FileManipulation.FindSimilarFiles(allResults, fullPath);
        FileMOV.UpdateSequenceAnchors(allResults);

        Console.WriteLine($"Metadata scan complete. {allResults.Count} files loaded.");

        if (!skipAuditCsvOutput && allResults.Count > 0)
        {
            Console.WriteLine("Writing audit CSV...");
            FileCSV.WriteAuditCsv(allResults, "_ImageFileAudit", fullPath);
        }

        // Check if the configured author file exists in the folder.
        bool authorFileExists = File.Exists(Path.Combine(fullPath, FileReadme.README_FILENAME));
        if (!authorFileExists)
        {
            Console.WriteLine($"Notice: {FileReadme.README_FILENAME} not found in the specified directory, creating one from scanned metadata...");
            var cameraGroups = BuildAuthorGroupsFromResults(allResults);
            FileReadme.CreateReadmeFromCameraGroups(fullPath, cameraGroups);
            Console.WriteLine($"{FileReadme.README_FILENAME} created. Please review its contents before proceeding.");
            return;
        }
        // if -go or -undo is not specified, exit
        else if (!executeRename && !undoRename)
        {
            Console.WriteLine($"{FileReadme.README_FILENAME} found in the specified directory.");
            Console.WriteLine("No rename action requested. Use -go to rename files or -undo to revert.");
            return;
        }
        
        // Maybe this goes into a class file?
        var readme = new FileReadme(fullPath);
        readme.ReadReadme();

        // Find Author of each file
        Console.WriteLine("Parsing README and finding Authors...");
        FileManipulation.FindAuthors(allResults, readme);

        // Sort the results by BestDate
        Console.WriteLine("Sorting files...");
        FileManipulation.OrderFiles(allResults);

        // Rename files only if -go parameter is provided
        if (executeRename)
        {
            Console.WriteLine("Executing file renames...");
            FileManipulation.RenameFiles(allResults);
        }
        else if (!executeRename && !undoRename)
        {
            // If Undo is selected, do not mention rename.
            Console.WriteLine("To execute the file renames, run the command again with the -go parameter.");
        }

        if (undoRename)
        {
            Console.WriteLine("Undoing file renames...");
            FileManipulation.UndoRenameFiles(allResults, intRenameSize, readme);
        }

        Console.WriteLine(new string('=', lineWidth));
        
        //Console.WriteLine("Processing complete. (needed for Visual Studio Code to see the output) Press any key to exit...");
        //Console.ReadKey();
        //Console.Read(); // For debug console when input isn't really possible. 
    }

    private static SortingHat.CameraGroup[] BuildAuthorGroupsFromResults(List<FileProcessResult> allResults)
    {
        var metadata = allResults
            .Where(r =>
                !r.Status.Equals("Similar", StringComparison.OrdinalIgnoreCase) &&
                (r.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                 r.FileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                 r.FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                 r.FileName.EndsWith(".heic", StringComparison.OrdinalIgnoreCase) ||
                 r.FileName.EndsWith(".mov", StringComparison.OrdinalIgnoreCase)))
            .Select(r => (r.FileName, r.CameraModel));

        return SortingHat.BuildAuthorGroupsFromFileMetadata(metadata);
    }

}