using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Chaos.NaCl;
using System.Security.Cryptography;


namespace DeploymentTokenTestClient { 
    public class TestClient
    {
        private readonly string deploymentToken;
        private readonly string serverUrl;
        private readonly bool useHttp;
        private readonly HttpClient httpClient = new HttpClient();

        public byte[] edPrivateKey;
        public byte[] edPublicKey;
        public byte[] curvePrivateKey;
        public byte[] curvePublicKey;
        public static string PROD_URL = "api.evosecurity.com";
        public static string STAGING_URL = "staging.evosecurity.com";
        public static string URL = STAGING_URL;


        public TestClient(string token, string url = null, bool http = false)
        {
            deploymentToken = token;
            serverUrl = url ?? STAGING_URL;
            useHttp = http;
        }

        public TestClient()
        {

        }

        public void GenerateKeyPairs()


        {
            // Generate Ed25519 keypair from seed
            byte[] privateKeySeed = new byte[32];
            new RNGCryptoServiceProvider().GetBytes(privateKeySeed);
            Ed25519.KeyPairFromSeed(out  edPublicKey, out edPrivateKey, privateKeySeed);

            // Generate Curve25519 keypair
             curvePrivateKey = new byte[32];
            new RNGCryptoServiceProvider().GetBytes(curvePrivateKey);
             curvePublicKey = MontgomeryCurve25519.GetPublicKey(curvePrivateKey);

            // Convert to Base64
            string edPublicKeyBase64 = Convert.ToBase64String(edPublicKey);
            string edPrivateKeySeedBase64 = Convert.ToBase64String(privateKeySeed); // Only seed needed for Ruby
            string curvePublicKeyBase64 = Convert.ToBase64String(curvePublicKey);
            string curvePrivateKeyBase64 = Convert.ToBase64String(curvePrivateKey);

            // Print in ENV format
            Console.WriteLine("SERVER_PRIVATE_KEY=" + edPrivateKeySeedBase64);
            Console.WriteLine("SERVER_PUBLIC_KEY=" + edPublicKeyBase64);
            Console.WriteLine("X_PUBLIC_KEY=" + curvePublicKeyBase64);
            Console.WriteLine("X_PRIVATE_KEY=" + curvePrivateKeyBase64);
        }
        public async Task<bool> ConnectRedeploymentAsync()
        {
            // Generate keys
            GenerateKeyPairs();
            string edPublicKeyBase64 = Convert.ToBase64String(edPublicKey);

            var payload = new
            {
                connect_redeployment_token = new
                {
                    access_token = "wTVugEClB8ppEx57lflEPAupDPM9Bb9mNm97M11c", // your known good token
                    secret = "ezcbooWZ6K29xaoWsDeHifGmTvBoNmYp6GbRPW6l",                     // your known good secret
                    public_key = edPublicKeyBase64,                       // from GenerateKeyPairs()
                    machine_guid = "test-guid-999"
                }
            };

            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await httpClient.PostAsync(
                    $"https://{URL}/api/v3/agents/connect_redeployment_token",
                    content
                );

                Console.WriteLine("Response status code: " + response.StatusCode);
                Console.WriteLine("Message: " + await response.Content.ReadAsStringAsync());
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Connection error: " + ex.Message);
                return false;
            }
        }



        public async Task<bool> VerifyDeploymentTokenAsync(string token)
        {
            var payload = new
            {
                token = token
            };

            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var url = $"https://{URL}/api/v3/agents/verify_deployment_token";
                var response = await httpClient.PostAsync(
                    url,
                    content
                );
                Console.WriteLine($"Calling to {url}");
                Console.WriteLine($"Payload: {json}");
                Console.WriteLine("Response status code: " + response.StatusCode);
                string responseBody = await response.Content.ReadAsStringAsync();
                Console.WriteLine("Response body: " + responseBody);

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Token verification succeeded.");
                    return true;
                }
                else
                {
                    Console.WriteLine("Token verification failed.");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Connection error: " + ex.Message);
                return false;
            }
        }

        public async Task<bool> ConnectToServerAsync()
        {

            
            var timestamp = DateTime.UtcNow.ToString("o"); // ISO 8601 format
            byte[] nonceBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(nonceBytes);
            }

            var nonce = Convert.ToBase64String(nonceBytes);
            var signedPayload = new
            {
                deployment_token = deploymentToken,
                timestamp = timestamp,
                nonce = nonce,
                identifier = "some-unique-id",
                host_name = "DESKTOP-1234",
                kind = "windows",
                agent_version = "1.0.0"
            };

            var signedPayloadJson = JsonConvert.SerializeObject(signedPayload);
            var tokenSignature = Ed25519.Sign(Encoding.UTF8.GetBytes(signedPayloadJson), edPrivateKey);

            var payload = new
            {
                connect_deployment_token = new
                {
                    deployment_token = signedPayloadJson, // full JSON string
                    public_key = Convert.ToBase64String(edPublicKey),
                    x_public_key = Convert.ToBase64String(curvePublicKey),
                    signature = Convert.ToBase64String(tokenSignature),
                    identifier = signedPayload.identifier,
                    host_name = signedPayload.host_name,
                    kind = signedPayload.kind,
                    agent_version = signedPayload.agent_version,
                }
            };


            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            Console.WriteLine("Sending JSON to " + (useHttp ? "http://" : "https://") + serverUrl + "/api/v3/agents/connect_deployment_token:");
            Console.WriteLine(json);

            HttpResponseMessage response;
            try
            {
                response = await httpClient.PostAsync((useHttp ? "http://" : "https://") + serverUrl + "/api/v3/agents/connect_deployment_token", content);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Connection error: " + ex.Message);
                return false;
            }

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine("Server error: " + response.StatusCode);
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine("Error details: " + errorContent);
                return false;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var serverResponse = JsonConvert.DeserializeObject<ServerResponse>(responseJson);
            var handshake = serverResponse?.payload;
            if (handshake == null || !handshake.verified)
            {
                Console.WriteLine("Handshake verification failed.");
                return false;
            }
            Console.WriteLine("Payload verified: " + serverResponse.payload.verified);
            Console.WriteLine("Server signature: " + serverResponse.signature);
            Console.WriteLine("Environment: " + serverResponse.payload.environment);



            

            string signedJson = JsonConvert.SerializeObject(serverResponse.payload);
            Console.WriteLine(responseJson);
            var base64signature = Convert.FromBase64String(serverResponse.signature);
            var handshakePublicKey64 = Convert.FromBase64String(handshake.server_public_key);
            //bool validSignature = Ed25519.Verify(
            //    Convert.FromBase64String(serverResponse.signature),
            //    Encoding.UTF8.GetBytes(signedJson),
            //    Convert.FromBase64String(handshake.server_public_key)
            //);

            int payloadStart = responseJson.IndexOf("\"payload\":") + 10;
            int payloadEnd = responseJson.LastIndexOf(",\"signature\"");
            string rawPayloadJson = responseJson.Substring(payloadStart, payloadEnd - payloadStart);
            bool validSignature = Ed25519.Verify(
                Convert.FromBase64String(serverResponse.signature),
                Encoding.UTF8.GetBytes(rawPayloadJson),
                Convert.FromBase64String(serverResponse.payload.server_public_key)
            );

            if (!validSignature)
            {
                Console.WriteLine("Server signature invalid.");
            }

            byte[] sharedKey = MontgomeryCurve25519.KeyExchange(
                Convert.FromBase64String(handshake.ephemeral_curve25519_public_key),
                curvePrivateKey
            );

            byte[] decrypted = XSalsa20Poly1305.TryDecrypt(
                Convert.FromBase64String(handshake.encrypted_secret),
                sharedKey,
                Convert.FromBase64String(handshake.nonce)
            );

            if (decrypted == null)
            {
                Console.WriteLine("Decryption failed or authentication check failed.");
                return false;
            }

            string secret = Encoding.UTF8.GetString(decrypted);
            Console.WriteLine("Decrypted secret: " + secret);
            Console.WriteLine("Echoed token: " + handshake.echoed_token);
            Console.WriteLine("Environment: " + handshake.environment);
            Console.WriteLine("Entire block:" + responseJson);

            return true;
        }
    }
}
