using System;
using System.Threading.Tasks;

namespace DeploymentTokenTestClient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // Determine mode
            string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "connect";
            string token = args.Length > 1 ? args[1] : null;

            switch (mode)
            {
                case "generate":
                    var client = new TestClient();
                    client.GenerateKeyPairs();
                    Console.WriteLine("Public:" + Convert.ToBase64String(client.edPublicKey));
                    Console.WriteLine("Private:" + Convert.ToBase64String(client.edPrivateKey));
                    break;

                case "redeploy":
                    Console.WriteLine("Running in redeployment mode...");
                    var redeployClient = new TestClient();
                    redeployClient.GenerateKeyPairs();

                    bool redeploySuccess = await redeployClient.ConnectRedeploymentAsync();
                    Console.WriteLine(redeploySuccess
                        ? "Redeployment completed successfully."
                        : "Redeployment failed.");
                    break;

                case "connect":
                    if (string.IsNullOrWhiteSpace(token))
                    {
                        Console.WriteLine("Please provide a deployment token for connect mode.");
                        Console.WriteLine("Usage: TestED25519.exe connect <deployment_token>");
                        return;
                    }

                    Console.WriteLine("Using deployment token: " + token);
                    var connectClient = new TestClient(token);
                    connectClient.GenerateKeyPairs();

                    bool connectSuccess = await connectClient.ConnectToServerAsync();
                    Console.WriteLine(connectSuccess
                        ? "Handshake completed successfully."
                        : "Handshake failed.");
                    break;

                case "verify":
                    if (string.IsNullOrWhiteSpace(token))
                    {
                        Console.WriteLine("Please provide a deployment token for verify mode.");
                        Console.WriteLine("Usage: TestED25519.exe verify <deployment_token>");
                        return;
                    }

                    Console.WriteLine("Verifying deployment token: " + token);
                    var verifyClient = new TestClient();
                    bool verifySuccess = await verifyClient.VerifyDeploymentTokenAsync(token);
                    Console.WriteLine(verifySuccess
                        ? "Token verification succeeded."
                        : "Token verification failed.");
                    break;

                default:
                    Console.WriteLine("Invalid mode specified. Use 'connect', 'redeploy', 'verify', or 'generate'.");
                    Console.WriteLine("Usage:");
                    Console.WriteLine("  TestED25519.exe connect <deployment_token>");
                    Console.WriteLine("  TestED25519.exe redeploy");
                    Console.WriteLine("  TestED25519.exe verify <deployment_token>");
                    Console.WriteLine("  TestED25519.exe generate");
                    break;
            }
        }
    }
}
