using System.Collections.Generic;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Configuration for FTP server connections
/// Used for uploading/downloading files via FTP or SFTP protocol
/// </summary>
public class FTPConnectionConfig : IConnectionConfig
{
    /// <summary>
    /// FTP server hostname or IP address
    /// Example: "ftp.example.com", "192.168.1.100"
    /// </summary>
    public string Host { get; set; }

    /// <summary>
    /// FTP server port number
    /// Default ports: 21 (FTP), 22 (SFTP), 990 (FTPS)
    /// </summary>
    public int Port { get; set; } = 21;

    /// <summary>
    /// Username for FTP authentication
    /// </summary>
    public string Username { get; set; }

    /// <summary>
    /// Password for FTP authentication
    /// </summary>
    public string Password { get; set; }

    /// <summary>
    /// Whether to use SFTP (SSH File Transfer Protocol) instead of standard FTP
    /// SFTP is more secure and uses SSH
    /// </summary>
    public bool UseSftp { get; set; }

    /// <summary>
    /// Whether to use FTPS (FTP over SSL/TLS) for encrypted connections
    /// Only applicable if UseSftp is false
    /// </summary>
    public bool UseFtps { get; set; }

    /// <summary>
    /// Whether to use passive mode for the FTP connection
    /// Passive mode is often required when behind firewalls/NAT
    /// </summary>
    public bool UsePassiveMode { get; set; } = true;

    /// <summary>
    /// Whether to validate the SSL certificate for SFTP/FTPS connections
    /// Set to false for self-signed certificates (not recommended for production)
    /// </summary>
    public bool ValidateSslCertificate { get; set; } = true;

    /// <summary>
    /// Default remote directory path on the FTP server
    /// Example: "/uploads", "/files", "/"
    /// </summary>
    public string RemoteDirectory { get; set; } = "/";

    /// <summary>
    /// Connection timeout in seconds
    /// Default: 30 seconds
    /// </summary>
    public int ConnectionTimeout { get; set; } = 30;

    /// <summary>
    /// Data connection timeout in seconds
    /// Default: 30 seconds
    /// </summary>
    public int DataConnectionTimeout { get; set; } = 30;

    /// <summary>
    /// Validates the FTP configuration
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Host))
            errors.Add("FTP Host is required");

        if (Port <= 0 || Port > 65535)
            errors.Add("FTP Port must be between 1 and 65535");

        if (string.IsNullOrWhiteSpace(Username))
            errors.Add("FTP Username is required");

        if (string.IsNullOrWhiteSpace(Password))
            errors.Add("FTP Password is required");

        if (ConnectionTimeout <= 0)
            errors.Add("Connection Timeout must be greater than 0");

        if (DataConnectionTimeout <= 0)
            errors.Add("Data Connection Timeout must be greater than 0");

        return errors;
    }
}
