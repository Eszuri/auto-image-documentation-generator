using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AutoDocxGenerator.Services
{
    public class SingleInstanceService
    {
        private const string MutexName = @"Global\AutoDocxGenerator_SingleInstance_Mutex";
        private const string PipeName = "AutoDocxGenerator_BatchPipe";

        public static async Task<List<string>?> TryHandleCommandLineAsync(string[] args)
        {
            // Extract file paths from arguments
            var inputPaths = ParseImageFilePaths(args);

            bool isPrimaryInstance;
            var mutex = new Mutex(true, MutexName, out isPrimaryInstance);

            if (!isPrimaryInstance)
            {
                // Secondary instance: Send paths to primary instance via Named Pipe
                if (inputPaths.Count > 0)
                {
                    try
                    {
                        using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
                        await client.ConnectAsync(1000);
                        using var writer = new StreamWriter(client, Encoding.UTF8);
                        foreach (var path in inputPaths)
                        {
                            await writer.WriteLineAsync(path);
                        }
                        await writer.FlushAsync();
                    }
                    catch
                    {
                        // Ignore connection errors if server closed
                    }
                }

                // Close secondary instance immediately
                mutex.Dispose();
                Environment.Exit(0);
                return null; // unreachable
            }

            // Primary instance: Collect file paths from self and pipe clients
            var collectedPaths = new List<string>(inputPaths);
            var cancellationTokenSource = new CancellationTokenSource();

            // Run Pipe Server task to gather paths from other instances spawned in batch
            Task pipeTask = Task.Run(async () =>
            {
                while (!cancellationTokenSource.IsCancellationRequested)
                {
                    try
                    {
                        using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 10, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                        
                        var waitForConnectionTask = server.WaitForConnectionAsync(cancellationTokenSource.Token);
                        var completedTask = await Task.WhenAny(waitForConnectionTask, Task.Delay(800, cancellationTokenSource.Token));

                        if (completedTask == waitForConnectionTask && server.IsConnected)
                        {
                            using var reader = new StreamReader(server, Encoding.UTF8);
                            string? line;
                            while ((line = await reader.ReadLineAsync()) != null)
                            {
                                if (!string.IsNullOrWhiteSpace(line) && File.Exists(line))
                                {
                                    lock (collectedPaths)
                                    {
                                        if (!collectedPaths.Contains(line, StringComparer.OrdinalIgnoreCase))
                                        {
                                            collectedPaths.Add(line);
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Timeout reached with no new connections
                            break;
                        }
                    }
                    catch
                    {
                        break;
                    }
                }
            }, cancellationTokenSource.Token);

            // Wait a small window for Explorer batch arguments to stream in
            await Task.Delay(1000);
            cancellationTokenSource.Cancel();
            try { await pipeTask; } catch { }

            mutex.ReleaseMutex();
            mutex.Dispose();

            return collectedPaths;
        }

        public static List<string> ParseImageFilePaths(string[] args)
        {
            var validExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".gif"
            };

            var paths = new List<string>();

            foreach (var arg in args)
            {
                if (string.IsNullOrWhiteSpace(arg) || arg.StartsWith("-")) continue;

                string cleaned = arg.Trim('"');
                if (File.Exists(cleaned) && validExtensions.Contains(Path.GetExtension(cleaned)))
                {
                    if (!paths.Contains(cleaned, StringComparer.OrdinalIgnoreCase))
                    {
                        paths.Add(cleaned);
                    }
                }
                else if (Directory.Exists(cleaned))
                {
                    var files = Directory.EnumerateFiles(cleaned, "*.*", SearchOption.TopDirectoryOnly)
                        .Where(f => validExtensions.Contains(Path.GetExtension(f)))
                        .OrderBy(f => f);

                    foreach (var file in files)
                    {
                        if (!paths.Contains(file, StringComparer.OrdinalIgnoreCase))
                        {
                            paths.Add(file);
                        }
                    }
                }
            }

            return paths;
        }
    }
}
