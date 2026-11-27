ARG LOGSTASH_BASE_IMAGE=logstash:9.0.1
FROM ${LOGSTASH_BASE_IMAGE}

ARG INSTALL_OPENSEARCH_PLUGIN=true

USER root

ENV JDBC_DRIVER_LIBRARY=/usr/share/logstash/drivers/mssql-jdbc.jar
ENV XPACK_MONITORING_ENABLED=false

# true = install from rubygems, gem = install from the local gem (rubygems.org not reachable, e.g. PKB), false = skip
# In "gem" mode logstash-plugin still probes https://artifacts.elastic.co for an offline pack before installing the .gem and fails
# with "certificate verify failed" behind the PKB proxy; LOGSTASH_PACK_URL pointing to a closed local port makes it skip that probe.
# Even with --local, "bundle install" then refreshes vendor/cache ("Updating files in vendor/cache") and queries rubygems.org for it
# (Logstash patches Bundler's cached_gem to fetch remotely). Logstash does not pass "--no-cache", so the sed below adds it to bundler_arguments.
# DEBUG=1 prints the real error instead of 10 silent retries; remove it once the build works.
# Copy the directory so online builds do not require the optional local gem.
COPY drivers/ /tmp/logstash-drivers/
RUN set -e; \
    if [ "$INSTALL_OPENSEARCH_PLUGIN" = "gem" ]; then \
        if [ ! -f /tmp/logstash-drivers/logstash-output-opensearch-2.1.1-java.gem ]; then \
            echo "INSTALL_OPENSEARCH_PLUGIN=gem requires drivers/logstash-output-opensearch-2.1.1-java.gem" >&2; \
            exit 1; \
        fi; \
        sed -i '/arguments << "--no-prune"/a\          arguments << "--no-cache"' /usr/share/logstash/lib/bootstrap/bundler.rb; \
        grep -n -B1 -A1 -e '--no-cache' /usr/share/logstash/lib/bootstrap/bundler.rb; \
        DEBUG=0 LOGSTASH_PACK_URL=http://127.0.0.1:9 logstash-plugin install --no-verify --local /tmp/logstash-drivers/logstash-output-opensearch-2.1.1-java.gem; \
    elif [ "$INSTALL_OPENSEARCH_PLUGIN" = "true" ]; then \
        logstash-plugin install logstash-output-opensearch; \
    fi; \
    rm -rf /tmp/logstash-drivers; \
    echo "Installed plugin version:"; \
    logstash-plugin list --verbose | grep "^logstash-output-opensearch"

COPY --chown=1000:0 config/*.yml /usr/share/logstash/config/
COPY --chown=1000:0 drivers/mssql-jdbc-13.6.0.jre11.jar /usr/share/logstash/drivers/mssql-jdbc.jar
COPY --chown=1000:0 pipelines/*.conf /usr/share/logstash/pipeline/

RUN chmod 0644 /usr/share/logstash/config/*.yml /usr/share/logstash/pipeline/*.conf /usr/share/logstash/drivers/*.jar

USER 1000