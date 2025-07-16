FROM rabbitmq:3.10.25-management
EXPOSE 5672
EXPOSE 15672

HEALTHCHECK --interval=5s --timeout=3s \
    CMD rabbitmq-diagnostics check_port_connectivity || exit 1
