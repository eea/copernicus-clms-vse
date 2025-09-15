from enum import Enum


class ActivityType(Enum):
    CommentAdded = 'comment_added'
    JobAborted = 'job_aborted'
    JobComplete = 'job_complete'
    JobFailed = 'job_failed'
    JobStarted = 'job_started'
    JobStepComplete = 'job_step_complete'
    JobStepFailed = 'job_step_failed'
    JobStepSkipped = 'job_step_skipped'
    JobStepStarted = 'job_step_started'
    ObjectCreated = 'object_created'
