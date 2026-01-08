public class ServerResponse
{
    public string signature { get; set; }
    public HandshakePayload payload { get; set; }
}

public class HandshakePayload
{
    public bool verified { get; set; }
    public string environment { get; set; }
    public string echoed_token { get; set; }
    public string server_public_key { get; set; }
    public string encrypted_secret { get; set; }
    public string nonce { get; set; }
    public string ephemeral_curve25519_public_key { get; set; }
    public Settings settings { get; set; }
}

public class Settings
{
    public bool enableElevation { get; set; }
    public bool requireElevationForAdmins { get; set; }
    public bool enableJit { get; set; }
    public bool forceEvoLogin { get; set; }
    public bool preventElevatedLoginsRDP { get; set; }
    public string authentication_mode { get; set; }
    public int mfaGracePeriod { get; set; }
}

public class HandshakeResponse
{
    public bool verified { get; set; }
    public string client_id { get; set; }
    public string echoed_token { get; set; }
    public string error { get; set; }
    public string note { get; set; }
    public string server_public_key { get; set; }
    public string signature { get; set; }
    public string environment { get; set; }
    public string encrypted_secret { get; set; }
    public string nonce { get; set; }
    public string ephemeral_curve25519_public_key { get; set; }

    public Setting settings { get; set; }
}

public class Setting
{
    public string enableElevation;
    public string requireElevationForAdmins;
    public string enableJit;
    public string forceEvoLogin;
    public string preventElevatedLoginsRDP;
    public string authentication_mode;
    public string mfaGracePeriod;
}
