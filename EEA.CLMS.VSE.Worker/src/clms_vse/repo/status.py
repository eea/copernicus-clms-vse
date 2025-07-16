from enum import Enum


class Status(Enum):
    Complete = 'complete'
    Failed = 'failed'
    Ongoing = 'ongoing'
    Pending = 'pending'
    Skipped = 'skipped'
    Started = 'started'
