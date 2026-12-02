namespace vectorapp.Configuration;

/// <summary>
/// Enum representing the types of connections that can be configured in the system
/// </summary>
public enum ConnectionType
{
    /// <summary>
    /// SMTP server connection for sending emails
    /// </summary>
    Smtp,

    /// <summary>
    /// Email service connection (e.g., SendGrid, Office 365)
    /// </summary>
    Email,

    /// <summary>
    /// SQL database connection
    /// </summary>
    Sql,

    /// <summary>
    /// FTP server connection for uploading/downloading files
    /// Supports FTP, SFTP, and FTPS protocols
    /// </summary>
    Ftp,

    /// <summary>
    /// Azure Blob Storage connection for cloud-based file storage
    /// </summary>
    AzureBlobStorage
}

