"""
Standalone script for testing sending message to RabbitMQ to be consumed by Celery worker
"""

import json
import uuid

from logzero import logger
import pika


def main():
    """
    Send simple task to RabbitMQ for development purpose
    """
    # Connect to RabbitMQ
    connection = pika.BlockingConnection(
        pika.ConnectionParameters(host='localhost'))
    channel = connection.channel()

    result = channel.queue_declare(queue='celery', durable=True)
    callback_queue = result.method.queue

    # Test categorical raster workflow
    task = 'tasks.run_validation'
    args = ()
    module_version = 20
    job_id = 1
    invalid_values = [254, 255]

    # Step 1: Boundary check
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.boundary_check',
        'job_id': job_id,
        'step_id': 1
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 2: Checksum verification
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.checksum_verification',
        'job_id': job_id,
        'step_id': 2
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 3: Raster layer extraction
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.raster_layer_extraction',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 3
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 4: Confusion matrix whole extent
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'count',
        'scenario': 'EEA38',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 4
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 5: Confusion matrix BGR
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'count',
        'scenario': 'BGR',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 5
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 6: Confusion matrix VA
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'count',
        'scenario': 'VA',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 6
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 7: Confusion matrix whole extent
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'weighted',
        'scenario': 'EEA38',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 8
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 8: Confusion matrix BGR
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'weighted',
        'scenario': 'BGR',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 9
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 9: Confusion matrix VA
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'weighted',
        'scenario': 'VA',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 10
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 10: Confusion matrix whole extent
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'accuracy',
        'scenario': 'EEA38',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 11
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 11: Confusion matrix BGR
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'accuracy',
        'scenario': 'BGR',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 12
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Step 12: Confusion matrix VA
    kwargs = {
        'version': module_version,
        'validation_task_name': 'validation.confusion_matrix',
        'confusion_matrix_type': 'accuracy',
        'scenario': 'VA',
        'invalid_values': invalid_values,
        'job_id': job_id,
        'step_id': 13
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    # Job finalisation
    kwargs = {
        'version': module_version,
        'validation_task_name': 'job_finalisation',
        'job_id': job_id,
        'step_id': 7
    }
    publish_message(channel, callback_queue, task, args, kwargs)

    connection.close()


def publish_message(channel: pika.adapters.blocking_connection.BlockingChannel, callback_queue: str, task: str, args: tuple, kwargs: dict = {}):
    """
    Publish message following version 2 of the message protocol
    See: https://docs.celeryq.dev/en/stable/internals/protocol.html#version-2
    """
    task_id = uuid.uuid4()
    body = json.dumps((args, kwargs, None)).encode('utf-8')
    application_headers = {
        'id': str(task_id),
        'lang': 'py',
        'task': task
    }

    pika_properties = pika.BasicProperties(
        headers=application_headers,
        correlation_id=str(task_id),
        content_type='application/json',
        content_encoding='utf-8',
        reply_to=callback_queue
    )
    channel.basic_publish(exchange='', routing_key='VseJobQueue', body=body, properties=pika_properties)

    logger.info(f" [x] Sent task: {task}, with args: {args}, and kwargs {kwargs}")


if __name__ == '__main__':
    try:
        main()
    except Exception as e:
        logger.exception(e)
