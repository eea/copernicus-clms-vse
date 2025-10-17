FROM rabbitmq:3.11.18-management
EXPOSE 5672
EXPOSE 15672

HEALTHCHECK --interval=5s --timeout=3s \
    CMD rabbitmq-diagnostics check_port_connectivity || exit 1

# Run as rabbitmq to fix following start-up issue: https://github.com/docker-library/rabbitmq/issues/114
USER rabbitmq

# Override default command to allow enabling of feature flags on server start-up
# NOTE: This is necessary because RABBITMQ_FEATURE_FLAGS only applies when creating new
#       nodes, whereas when we are running on ECS, the nodes already exist (after the
#       very first launch at least) as they are stored persistently on EFS; see:
#       https://www.rabbitmq.com/docs/feature-flags
CMD (rabbitmqctl wait --pid 1 --timeout 60 && rabbitmqctl enable_feature_flag all) & rabbitmq-server
