"""
Standalone script for testing receiving results from Celery worker
"""

from logzero import logger
import pika


def main():
    """
    Receive results send back by the Celery worker
    """
    # Connect to RabbitMQ
    connection = pika.BlockingConnection(
        pika.ConnectionParameters(host='localhost'))
    channel = connection.channel()

    channel.queue_declare(queue='celery', durable=True)
    channel.basic_consume(queue='celery', on_message_callback=on_request, auto_ack=True)

    logger.info(" [x] Awaiting RPC requests")
    channel.start_consuming()


def on_request(ch, method, props, body):
    print(body)


if __name__ == '__main__':
    try:
        main()
    except Exception as e:
        logger.exception(e)
