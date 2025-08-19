FROM rabbitmq:3.10.25-management
EXPOSE 5672
EXPOSE 15672

HEALTHCHECK --interval=5s --timeout=3s \
    CMD rabbitmq-diagnostics check_port_connectivity || exit 1

# Run as rabbitmq to fix following start-up issue: https://github.com/docker-library/rabbitmq/issues/114
USER rabbitmq
