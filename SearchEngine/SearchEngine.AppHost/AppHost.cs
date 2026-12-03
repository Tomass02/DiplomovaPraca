
// OpenSearch
const string OPEN_SEARCH_CONTAINER_NAME = "opensearch";
string containerImage_OpenSearch = "opensearchproject/opensearch";
string containerImage_OpenSearch_Tag = "3";
const int OpenSearchHostPort = 9201;
const int OpenSearchApiContainerPort = 9200;
const int OpenSearchPerfAnalyzerPort = 9600;
const string OpenSearchIndexName = "klient";

//open search dashboard
string containerImage_OpenSearchDashboard = "opensearchproject/opensearch-dashboards";
string containerImage_OpenSearchDashboard_Tag = "3";
string aspire_container_runtime = "docker";
const int OpenSearchDashboardsPort = 5601;

//logstash
var containerImage_LogStash_Image = "searchengine-logstash-custom";
var containerImage_LogStash_Tag = "9.0.1";
var logStashBaseImage = "logstash:9.0.1";
var logStashInstallOpenSearchPlugin = "true";

//SQL
const int SqlPort = 1433;
string SqlJdbcConnectionString = "jdbc:sqlserver://sqlserver:1433;databaseName=master;encrypt=false;trustServerCertificate=true";
string SqlPKBConnectionString = "Data Source=10.5.21.18;Initial Catalog=MAC_E1;Integrated Security=True;Trust Server Certificate=True";

// Prima banka local development: existing SQL Server is used, images come from gitlab.pkb.sk private container registry
bool isPkb = Environment.UserDomainName == "PKB";
if (isPkb)
{
    aspire_container_runtime = "podman";
    containerImage_OpenSearch = "gitlab.pkb.sk:5050/prima/pbi/opensearch";
    logStashBaseImage = "gitlab.pkb.sk:5050/prima/pbi/logstash:9.0.1";
    logStashInstallOpenSearchPlugin = "gem";
    containerImage_OpenSearchDashboard = "gitlab.pkb.sk:5050/prima/pbi/opensearch-dashboards";
    containerImage_OpenSearch_Tag = "latest";
    containerImage_OpenSearchDashboard_Tag = "latest";
    // Windows authentication from the Linux container goes through pure-Java NTLM (credentials come from the mssql-domain-* parameters)
    SqlJdbcConnectionString = "jdbc:sqlserver://10.5.21.18:1433;databaseName=COP;integratedSecurity=true;authenticationScheme=NTLM;domain=PKB;encrypt=false;trustServerCertificate=true";


}

Environment.SetEnvironmentVariable("ASPIRE_CONTAINER_RUNTIME", aspire_container_runtime);


var builder = DistributedApplication.CreateBuilder(args);

// ***************** SQL Server ***************************
// SQL password is needed only for the SQL Server container; PKB uses Windows authentication
IResourceBuilder<ParameterResource>? sqlPassword = isPkb ? null : builder.AddParameter("sql-password", secret: true);

// On PKB an existing database is used, so no container is created
IResourceBuilder<SqlServerServerResource>? sqlServer = null;
ReferenceExpression sqlConnectionString;
if (isPkb)
{
    sqlConnectionString = ReferenceExpression.Create($"{SqlPKBConnectionString}");
}
else
{
    sqlServer = builder.AddSqlServer("sqlserver", password: sqlPassword!, port: SqlPort)
        .WithLifetime(ContainerLifetime.Persistent)
        .WithDataVolume();
    sqlConnectionString = sqlServer.Resource.ConnectionStringExpression;
}

// ***************** OpenSearch ***************************
var opensearchUsername = builder.AddParameter("opensearch-username");
var opensearchPassword = builder.AddParameter("opensearch-password", secret: true);

var openSearchInstance = builder.AddContainer(name: OPEN_SEARCH_CONTAINER_NAME, image: containerImage_OpenSearch, tag: containerImage_OpenSearch_Tag)
    .WithEnvironment(name: "OPENSEARCH_USERNAME", parameter: opensearchUsername)
    .WithEnvironment(name: "OPENSEARCH_PASSWORD", parameter: opensearchPassword)
    .WithEnvironment(name: "discovery.type", value: "single-node")
    .WithEnvironment(name: "network.host", value: "0.0.0.0") // Ensure the node is accessible
    .WithEnvironment(name: "DISABLE_SECURITY_PLUGIN", value: "true") // Disable security plugin for testing
    .WithEnvironment(name: "bootstrap.memory_lock", value: "true") // Disable JVM heap memory swapping
    .WithHttpEndpoint(port: OpenSearchHostPort, targetPort: OpenSearchApiContainerPort, name: $"{OPEN_SEARCH_CONTAINER_NAME}-api") // expose the REST API port
    .WithHttpEndpoint(port: OpenSearchPerfAnalyzerPort, targetPort: OpenSearchPerfAnalyzerPort, name: $"{OPEN_SEARCH_CONTAINER_NAME}-perfanalyzer")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithVolume(name: "opensearch-data", target: "/usr/share/opensearch/data");

if (sqlServer is not null)
{
    openSearchInstance.WaitFor(sqlServer);
}

// Database deploy runs only against the SQL Server container, never against the existing PKB database
IResourceBuilder<IResource>? databaseDeploy = null;
if (sqlServer is not null)
{
    databaseDeploy = builder.AddDotnetProject(name: "database-deploy", path: @"..\SearchEngine.DatabaseDeploy\SearchEngine.DatabaseDeploy.csproj")
        .WithEnvironment(name: "DB_DEPLOY_SQL_SERVER", value: "sqlserver")
        .WithEnvironment(name: "DB_DEPLOY_SQL_DATABASE", value: "master")
        .WithEnvironment(name: "DB_DEPLOY_CONNECTION_STRING", sqlConnectionString)
        .WithEnvironment(name: "GENERATE_DATA", value: "true")
        .WithReference(sqlServer)
        .WaitFor(sqlServer);
}

var openSearchIngest = builder.AddDotnetProject(name: "opensearch-ingest", path: @"..\SearchEngine.OpenSearchIngest\SearchEngine.OpenSearchIngest.csproj")
    .WaitFor(openSearchInstance)
    .WithEnvironment(name: "OPENSEARCH_URI", value: "http://localhost:" + OpenSearchHostPort)
    .WithEnvironment(name: "OPENSEARCH_INDEX", value: OpenSearchIndexName)
    .WithEnvironment(name: "OPENSEARCH_USERNAME", parameter: opensearchUsername)
    .WithEnvironment(name: "OPENSEARCH_PASSWORD", parameter: opensearchPassword)
    .WithEnvironment(name: "DB_DEPLOY_CONNECTION_STRING", sqlConnectionString);

if (databaseDeploy is not null)
{
    openSearchIngest.WaitFor(databaseDeploy);
}

builder.AddContainer(name: "opensearch-dashboards", image: containerImage_OpenSearchDashboard, tag: containerImage_OpenSearchDashboard_Tag)
    .WaitFor(openSearchIngest)
    .WithEnvironment(name: "OPENSEARCH_USERNAME", parameter: opensearchUsername)
    .WithEnvironment(name: "OPENSEARCH_PASSWORD", parameter: opensearchPassword)
    .WithEnvironment(name: "DISABLE_SECURITY_DASHBOARDS_PLUGIN", value: "true")
    .WithEnvironment(name: "OPENSEARCH_HOSTS", "http://" + OPEN_SEARCH_CONTAINER_NAME + ":" + OpenSearchApiContainerPort)
    .WithHttpEndpoint(port: OpenSearchDashboardsPort, targetPort: OpenSearchDashboardsPort, name: "UI")
    .WithLifetime(ContainerLifetime.Persistent);

// ***************** Logstash ***************************
var logstash = builder.AddContainer(name: "logstash", image: containerImage_LogStash_Image, tag: containerImage_LogStash_Tag)
    .WithDockerfile("./logstash")
    .WithBuildArg("LOGSTASH_BASE_IMAGE", logStashBaseImage)
    .WithBuildArg("INSTALL_OPENSEARCH_PLUGIN", logStashInstallOpenSearchPlugin)
    .WaitFor(openSearchInstance)
    .WithEnvironment(name: "MSSQL_CONNECTION_STRING", value: SqlJdbcConnectionString)
    .WithEnvironment(name: "OPENSEARCH_INDEX", value: OpenSearchIndexName)
    .WithEnvironment(name: "OPENSEARCH_URL", value: "http://" + OPEN_SEARCH_CONTAINER_NAME + ":" + OpenSearchApiContainerPort)
    .WithEnvironment(name: "XPACK_MONITORING_ENABLED", value: "false")
    .WithLifetime(ContainerLifetime.Persistent);

var serviceClientSearch = builder.AddDotnetProject(name: "ServiceClientSearch", path: @"..\SearchEngine.ServiceClientSearch\ServiceClientSearch\ServiceClientSearch.csproj")
    .WaitFor(openSearchInstance)
    .WithEnvironment(name: "OpenSearch__Uri", value: "http://localhost:" + OpenSearchHostPort)
    .WithEnvironment(name: "OpenSearch__Index", value: OpenSearchIndexName)
    .WithEnvironment(name: "OpenSearch__Username", parameter: opensearchUsername)
    .WithEnvironment(name: "OpenSearch__Password", parameter: opensearchPassword);

if (sqlPassword is not null)
{
    logstash
        .WithEnvironment(name: "MSSQL_USER", value: "sa")
        .WithEnvironment(name: "MSSQL_PASSWORD", parameter: sqlPassword);
}
else
{
    // Windows (domain) account used by the JDBC NTLM authentication
    var mssqlDomainUser = builder.AddParameter("mssql-domain-user");
    var mssqlDomainPassword = builder.AddParameter("mssql-domain-password", secret: true);
    logstash
        .WithEnvironment(name: "MSSQL_USER", parameter: mssqlDomainUser)
        .WithEnvironment(name: "MSSQL_PASSWORD", parameter: mssqlDomainPassword);
}

if (sqlServer is not null)
{
    logstash.WaitFor(sqlServer);
    serviceClientSearch.WaitFor(sqlServer);
}

builder.Build().Run();