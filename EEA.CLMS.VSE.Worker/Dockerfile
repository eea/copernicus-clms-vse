FROM condaforge/miniforge3:24.3.0-0

WORKDIR /opt/worker

# Create conda environment
COPY environment.yml .
RUN conda env create -n clms_vse -f environment.yml

# Copy the application code
COPY src/ .

# Invoke the main
# NOTE: Using '--no-capture-output' for stdout/stderr to not be captured,
#       see https://conda.io/projects/conda/en/latest/commands/run.html#named-arguments
CMD ["conda", "run", "--no-capture-output", "-n", "clms_vse", "python", "celery_app.py"]
